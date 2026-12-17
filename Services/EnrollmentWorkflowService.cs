using CourseRegistrationSystem.Data;
using CourseRegistrationSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace CourseRegistrationSystem.Services;

public class EnrollmentWorkflowService
{
    private readonly ApplicationDbContext _db;

    public EnrollmentWorkflowService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<Promotion?> GetActivePromotionAsync()
    {
        var now = DateTime.UtcNow;
        var active = await _db.Promotions
            .Where(p => p.IsActive && p.StartDate <= now && p.EndDate >= now)
            .OrderByDescending(p => p.DiscountPercent)
            .FirstOrDefaultAsync();

        return active ?? await _db.Promotions
            .Where(p => p.IsActive)
            .OrderByDescending(p => p.Id)
            .FirstOrDefaultAsync();
    }

    public decimal ComputeDiscountedFee(Course course, Promotion? promo)
    {
        if (course.IsFree || course.TuitionFee <= 0) return 0m;
        var now = DateTime.UtcNow;
        if (promo != null && promo.IsActive && promo.StartDate <= now && promo.EndDate >= now && promo.DiscountPercent > 0)
        {
            return Math.Max(0m, Math.Round(course.TuitionFee * (100m - promo.DiscountPercent) / 100m, 0));
        }
        return course.TuitionFee;
    }

    public async Task<(bool Success, string Message, Enrollment? Enrollment)> SubmitEnrollmentAsync(string studentUserId, int courseId)
    {
        var student = await _db.Users.FirstOrDefaultAsync(u => u.Id == studentUserId);
        if (student == null || !student.IsActive)
            return (false, "Active student account not found.", null);

        if (student.ApprovalStatus == "Rejected")
            return (false, "Your registration was rejected. Contact the University Office.", null);

        var course = await _db.Courses
            .Include(c => c.Meetings)
            .FirstOrDefaultAsync(c => c.Id == courseId && c.IsActive);
        if (course == null)
            return (false, "Course not found or inactive.", null);

        var now = DateTime.UtcNow;
        if (now < course.RegistrationStartDate || now > course.RegistrationEndDate)
            return (false, "Course registration window is currently closed.", null);

        var existingActive = await _db.Enrollments
            .AnyAsync(e => e.StudentUserId == studentUserId && e.CourseId == courseId && (e.Status == "Approved" || e.Status == "Pending"));
        if (existingActive)
            return (false, "You already have an active or pending registration for this course.", null);

        var seatCount = await _db.Enrollments
            .CountAsync(e => e.CourseId == courseId && (e.Status == "Approved" || e.Status == "Pending"));
        if (seatCount >= course.MaximumCapacity)
            return (false, "This course has reached maximum capacity.", null);

        var setting = await _db.RegistrationSettings.Where(s => s.IsActive).OrderByDescending(s => s.Id).FirstOrDefaultAsync();
        var maxCredits = setting?.MaxCreditsPerStudent ?? 18;
        var currentCredits = await _db.Enrollments
            .Include(e => e.Course)
            .Where(e => e.StudentUserId == studentUserId && (e.Status == "Approved" || e.Status == "Pending"))
            .SumAsync(e => e.Course.CreditHours);
        if (currentCredits + course.CreditHours > maxCredits)
            return (false, $"Registering would exceed the {maxCredits}-credit limit.", null);

        // Schedule conflict check
        var existingMeetings = await _db.Enrollments
            .Where(e => e.StudentUserId == studentUserId && (e.Status == "Approved" || e.Status == "Pending"))
            .SelectMany(e => e.Course.Meetings)
            .ToListAsync();

        foreach (var newM in course.Meetings)
        {
            foreach (var oldM in existingMeetings)
            {
                if (newM.DayOfWeekName == oldM.DayOfWeekName &&
                    string.Compare(newM.StartTime, oldM.EndTime, StringComparison.Ordinal) < 0 &&
                    string.Compare(oldM.StartTime, newM.EndTime, StringComparison.Ordinal) < 0)
                {
                    return (false, $"Schedule conflict detected on {newM.DayOfWeekName} ({newM.StartTime}-{newM.EndTime}).", null);
                }
            }
        }

        var promo = await GetActivePromotionAsync();
        var feeDue = ComputeDiscountedFee(course, promo);
        var isWaived = course.IsFree || feeDue <= 0;

        var enrollment = new Enrollment
        {
            EnrollmentCode = $"ENR-{now.Year}-{Random.Shared.Next(100000, 999999)}",
            StudentUserId = studentUserId,
            CourseId = courseId,
            Status = "Pending",
            PaymentStatus = isWaived ? "Waived" : "Unpaid",
            PaymentAmount = feeDue,
            PaymentDeadline = course.RegistrationEndDate,
            Notes = "Submitted online; awaiting Admin & Account Office review."
        };

        _db.Enrollments.Add(enrollment);
        _db.AuditLogs.Add(new AuditLog
        {
            EventType = "ENROLLMENT_SUBMITTED",
            TargetType = "Enrollment",
            TargetId = enrollment.EnrollmentCode,
            Details = $"{student.FirstName} {student.LastName} ({student.StudentId}) submitted enrollment for {course.CourseCode}. Status: Pending."
        });

        await _db.SaveChangesAsync();
        return (true, "Enrollment submitted! Pending Admin approval and Account Office payment confirmation.", enrollment);
    }

    public async Task<(bool Success, string Message)> AdminApproveEnrollmentAsync(int enrollmentId)
    {
        var enr = await _db.Enrollments
            .Include(e => e.Student)
            .Include(e => e.Course)
            .FirstOrDefaultAsync(e => e.Id == enrollmentId);
        if (enr == null) return (false, "Enrollment not found.");

        if (!enr.Student.IdVerified || enr.Student.ApprovalStatus != "Approved")
            return (false, "Student physical ID must be verified at the University Office and approved before approving course enrollments.");

        if (!enr.Course.IsFree && enr.PaymentAmount > 0 && enr.PaymentStatus != "Paid")
            return (false, "Tuition payment must be confirmed at the University Account Office before approving this enrollment.");

        enr.Status = "Approved";
        _db.AuditLogs.Add(new AuditLog
        {
            EventType = "ENROLLMENT_APPROVED",
            TargetType = "Enrollment",
            TargetId = enr.EnrollmentCode,
            Details = $"Admin approved {enr.Student.StudentId} for {enr.Course.CourseCode}."
        });
        await _db.SaveChangesAsync();
        return (true, "Enrollment approved.");
    }
}

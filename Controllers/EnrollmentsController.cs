using CourseRegistrationSystem.Data;
using CourseRegistrationSystem.Models;
using CourseRegistrationSystem.Services;
using CourseRegistrationSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CourseRegistrationSystem.Controllers;

[Authorize]
public class EnrollmentsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly EnrollmentWorkflowService _workflow;

    public EnrollmentsController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        EnrollmentWorkflowService workflow)
    {
        _db = db;
        _userManager = userManager;
        _workflow = workflow;
    }

    public async Task<IActionResult> Dashboard()
    {
        var user = await _db.Users
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.Id == _userManager.GetUserId(User));
        if (user == null) return RedirectToAction("Login", "Account");

        if (User.IsInRole("Admin"))
            return RedirectToAction("Dashboard", "Admin");

        var setting = await _db.RegistrationSettings
            .Where(s => s.IsActive)
            .OrderByDescending(s => s.Id)
            .FirstOrDefaultAsync();

        var myEnrollments = await _db.Enrollments
            .Include(e => e.Course).ThenInclude(c => c.Department)
            .Include(e => e.Course).ThenInclude(c => c.Meetings)
            .Where(e => e.StudentUserId == user.Id)
            .OrderByDescending(e => e.EnrollmentDate)
            .ToListAsync();

        var activeEnrollments = myEnrollments
            .Where(e => e.Status == "Approved" || e.Status == "Pending")
            .ToList();

        var upcoming = activeEnrollments
            .SelectMany(e => e.Course.Meetings.Select(m => new UpcomingMeetingRow
            {
                CourseId = e.CourseId,
                CourseCode = e.Course.CourseCode,
                CourseName = e.Course.CourseName,
                DayOfWeekName = m.DayOfWeekName,
                StartTime = m.StartTime,
                EndTime = m.EndTime,
                Classroom = string.IsNullOrWhiteSpace(m.Classroom) ? e.Course.Classroom : m.Classroom
            }))
            .Take(8)
            .ToList();

        var promo = await _workflow.GetActivePromotionAsync();
        var recentCourses = await _db.Courses
            .Include(c => c.Department)
            .Where(c => c.IsActive)
            .OrderByDescending(c => c.CreatedAt)
            .Take(5)
            .ToListAsync();

        var enrollCounts = await _db.Enrollments
            .Where(e => e.Status == "Approved" || e.Status == "Pending")
            .GroupBy(e => e.CourseId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        var now = DateTime.UtcNow;
        var announcements = await _db.Announcements
            .Where(a => a.IsActive && (!a.ExpiryDate.HasValue || a.ExpiryDate >= now))
            .OrderByDescending(a => a.CreatedAt)
            .Take(5)
            .ToListAsync();

        var vm = new StudentDashboardViewModel
        {
            Student = user,
            CurrentTermLabel = setting != null ? $"{setting.Semester} {setting.AcademicYear}" : "Fall 2026-2027",
            AvailableCourses = await _db.Courses.CountAsync(c => c.IsActive),
            MyRegisteredCourses = activeEnrollments.Count,
            TotalRegisteredCredits = activeEnrollments.Sum(e => e.Course.CreditHours),
            MaxCredits = setting?.MaxCreditsPerStudent ?? 18,
            PendingEnrollments = myEnrollments.Count(e => e.Status == "Pending"),
            UnpaidEnrollments = myEnrollments.Count(e => e.Status == "Pending" && e.PaymentStatus == "Unpaid"),
            MyEnrollments = activeEnrollments,
            UpcomingClasses = upcoming,
            RecentlyAddedCourses = recentCourses.Select(c => new CourseCardViewModel
            {
                Id = c.Id,
                CourseCode = c.CourseCode,
                CourseName = c.CourseName,
                DepartmentName = c.Department.DepartmentName,
                MaximumCapacity = c.MaximumCapacity,
                EnrolledCount = enrollCounts.GetValueOrDefault(c.Id, 0),
                IsFree = c.IsFree,
                TuitionFee = c.TuitionFee,
                DiscountedFee = _workflow.ComputeDiscountedFee(c, promo)
            }).ToList(),
            Announcements = announcements
        };

        return View(vm);
    }

    public async Task<IActionResult> Index()
    {
        var user = await _db.Users
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.Id == _userManager.GetUserId(User));
        if (user == null) return RedirectToAction("Login", "Account");

        var enrollments = await _db.Enrollments
            .Include(e => e.Course)
            .ThenInclude(c => c.Department)
            .Where(e => e.StudentUserId == user.Id)
            .OrderByDescending(e => e.EnrollmentDate)
            .ToListAsync();

        ViewBag.Student = user;
        return View(enrollments);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(int courseId)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return RedirectToAction("Login", "Account");

        var (success, message, _) = await _workflow.SubmitEnrollmentAsync(userId, courseId);
        TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = _userManager.GetUserId(User);
        var enr = await _db.Enrollments
            .Include(e => e.Course)
            .FirstOrDefaultAsync(e => e.Id == id && e.StudentUserId == userId);

        if (enr == null)
        {
            TempData["ErrorMessage"] = "Enrollment record not found.";
            return RedirectToAction(nameof(Index));
        }

        enr.Status = "Cancelled";
        enr.CancellationDate = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Enrollment for {enr.Course.CourseCode} cancelled.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Schedule()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return RedirectToAction("Login", "Account");

        var activeCourses = await _db.Enrollments
            .Include(e => e.Course)
            .ThenInclude(c => c.Meetings)
            .Where(e => e.StudentUserId == user.Id && (e.Status == "Approved" || e.Status == "Pending"))
            .ToListAsync();

        ViewBag.Student = user;
        return View(activeCourses);
    }

    public async Task<IActionResult> History(string? semester, string? academicYear, string? status)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return RedirectToAction("Login", "Account");

        var query = _db.Enrollments
            .Include(e => e.Course).ThenInclude(c => c.Department)
            .Where(e => e.StudentUserId == userId);

        if (!string.IsNullOrEmpty(semester))
            query = query.Where(e => e.Course.Semester == semester);
        if (!string.IsNullOrEmpty(academicYear))
            query = query.Where(e => e.Course.AcademicYear == academicYear);
        if (!string.IsNullOrEmpty(status))
            query = query.Where(e => e.Status == status);

        var enrollments = await query.OrderByDescending(e => e.EnrollmentDate).ToListAsync();
        return View(new StudentHistoryViewModel
        {
            Enrollments = enrollments,
            Semester = semester,
            AcademicYear = academicYear,
            Status = status
        });
    }

    public async Task<IActionResult> Summary()
    {
        var user = await _db.Users
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.Id == _userManager.GetUserId(User));
        if (user == null) return RedirectToAction("Login", "Account");

        var setting = await _db.RegistrationSettings
            .Where(s => s.IsActive)
            .OrderByDescending(s => s.Id)
            .FirstOrDefaultAsync();

        var enrollments = await _db.Enrollments
            .Include(e => e.Course).ThenInclude(c => c.Department)
            .Where(e => e.StudentUserId == user.Id)
            .OrderByDescending(e => e.EnrollmentDate)
            .ToListAsync();

        var active = enrollments.Where(e => e.Status == "Approved" || e.Status == "Pending").ToList();

        return View(new StudentSummaryViewModel
        {
            Student = user,
            Enrollments = enrollments,
            TotalActiveCredits = active.Sum(e => e.Course.CreditHours),
            MaxCredits = setting?.MaxCreditsPerStudent ?? 18,
            TotalPaidAmount = active.Where(e => e.PaymentStatus == "Paid").Sum(e => e.PaymentAmount),
            TotalUnpaidAmount = active.Where(e => e.PaymentStatus == "Unpaid").Sum(e => e.PaymentAmount)
        });
    }

    public async Task<IActionResult> DownloadSummaryCsv()
    {
        var user = await _db.Users
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.Id == _userManager.GetUserId(User));
        if (user == null) return RedirectToAction("Login", "Account");

        var enrollments = await _db.Enrollments
            .Include(e => e.Course).ThenInclude(c => c.Department)
            .Where(e => e.StudentUserId == user.Id)
            .OrderByDescending(e => e.EnrollmentDate)
            .ToListAsync();

        var columns = new[]
        {
            "Enrollment ID", "Student ID", "Student Name", "Course Code", "Course Name",
            "Department", "Semester", "Academic Year", "Credits", "Tuition / Receipt",
            "Payment Status", "Enrollment Status", "Submitted Date"
        };

        var rows = enrollments.Select(e => new[]
        {
            e.EnrollmentCode,
            user.StudentId ?? "Pending",
            $"{user.FirstName} {user.LastName}",
            e.Course.CourseCode,
            e.Course.CourseName,
            e.Course.Department.DepartmentName,
            e.Course.Semester,
            e.Course.AcademicYear,
            e.Course.CreditHours.ToString(),
            e.PaymentStatus == "Paid" ? $"${e.PaymentAmount:0.00} ({e.PaymentReceiptNumber})" : $"${e.PaymentAmount:0.00}",
            e.PaymentStatus,
            e.Status,
            e.EnrollmentDate.ToString("yyyy-MM-dd")
        });

        var bytes = ReportService.ToCsvBytes(columns, rows);
        var fileName = $"registration-summary-{(user.StudentId ?? user.Id)}.csv";
        return File(bytes, "text/csv; charset=utf-8", fileName);
    }

    public async Task<IActionResult> Announcements()
    {
        var now = DateTime.UtcNow;
        var announcements = await _db.Announcements
            .Where(a => a.IsActive && (!a.ExpiryDate.HasValue || a.ExpiryDate >= now))
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

        var promos = await _db.Promotions
            .Where(p => p.IsActive && p.StartDate <= now && p.EndDate >= now)
            .OrderByDescending(p => p.DiscountPercent)
            .ToListAsync();

        ViewBag.Promotions = promos;
        return View(announcements);
    }
}

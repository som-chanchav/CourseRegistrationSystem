using CourseRegistrationSystem.Data;
using CourseRegistrationSystem.Models;
using CourseRegistrationSystem.Services;
using CourseRegistrationSystem.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CourseRegistrationSystem.Controllers;

public class CoursesController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly EnrollmentWorkflowService _workflow;
    private readonly UserManager<ApplicationUser> _userManager;

    public CoursesController(
        ApplicationDbContext db,
        EnrollmentWorkflowService workflow,
        UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _workflow = workflow;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(
        string? search,
        int? departmentId,
        string? pricing,
        string? scheduleGroup,
        string? timeSlot)
    {
        var promo = await _workflow.GetActivePromotionAsync();
        var departments = await _db.Departments
            .Where(d => d.IsActive)
            .OrderBy(d => d.DepartmentName)
            .ToListAsync();

        var query = _db.Courses
            .Include(c => c.Department)
            .Include(c => c.Subjects.OrderBy(s => s.ModuleOrder))
            .Include(c => c.Meetings)
            .Where(c => c.IsActive);

        if (departmentId.HasValue)
            query = query.Where(c => c.DepartmentId == departmentId.Value);

        if (pricing == "free")
            query = query.Where(c => c.IsFree);
        else if (pricing == "paid")
            query = query.Where(c => !c.IsFree);

        var courses = await query.OrderBy(c => c.CourseCode).ToListAsync();

        var enrollCounts = await _db.Enrollments
            .Where(e => e.Status == "Approved" || e.Status == "Pending")
            .GroupBy(e => e.CourseId)
            .Select(g => new { CourseId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CourseId, x => x.Count);

        IEnumerable<Course> filtered = courses;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            filtered = filtered.Where(c =>
                c.CourseCode.ToLower().Contains(term) ||
                c.CourseName.ToLower().Contains(term) ||
                c.ProgramTitle.ToLower().Contains(term) ||
                c.InstructorName.ToLower().Contains(term) ||
                c.Subjects.Any(s => s.SubjectTitle.ToLower().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(scheduleGroup) || !string.IsNullOrWhiteSpace(timeSlot))
        {
            filtered = filtered.Where(c => c.Meetings.Any(m =>
            {
                bool matchGroup = string.IsNullOrWhiteSpace(scheduleGroup) ||
                    (scheduleGroup == "weekday" && m.ScheduleGroup == "Weekday") ||
                    (scheduleGroup == "weekend" && m.ScheduleGroup == "Weekend");
                bool matchSlot = string.IsNullOrWhiteSpace(timeSlot) ||
                    string.Equals(m.TimeSlotLabel, timeSlot, StringComparison.OrdinalIgnoreCase);
                return matchGroup && matchSlot;
            }));
        }

        var cards = filtered.Select(c => new CourseCardViewModel
        {
            Id = c.Id,
            CourseCode = c.CourseCode,
            CourseName = c.CourseName,
            ProgramTitle = c.ProgramTitle,
            Description = c.Description,
            DepartmentName = c.Department.DepartmentName,
            InstructorName = c.InstructorName,
            Classroom = c.Classroom,
            ImageUrl = c.ImageUrl,
            CreditHours = c.CreditHours,
            IsFree = c.IsFree,
            TuitionFee = c.TuitionFee,
            DiscountedFee = _workflow.ComputeDiscountedFee(c, promo),
            MaximumCapacity = c.MaximumCapacity,
            EnrolledCount = enrollCounts.GetValueOrDefault(c.Id, 0),
            Subjects = c.Subjects.ToList(),
            Meetings = c.Meetings.ToList()
        }).ToList();

        return View(new CatalogViewModel
        {
            ActivePromotion = promo,
            Departments = departments,
            Courses = cards,
            Search = search,
            DepartmentId = departmentId,
            Pricing = pricing,
            ScheduleGroup = scheduleGroup,
            TimeSlot = timeSlot
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var course = await _db.Courses
            .Include(c => c.Department)
            .Include(c => c.Subjects.OrderBy(s => s.ModuleOrder))
            .Include(c => c.Meetings)
            .FirstOrDefaultAsync(c => c.Id == id && c.IsActive);

        if (course == null) return NotFound();

        var promo = await _workflow.GetActivePromotionAsync();
        var enrolledCount = await _db.Enrollments
            .CountAsync(e => e.CourseId == id && (e.Status == "Approved" || e.Status == "Pending"));

        bool alreadyEnrolled = false;
        string? existingStatus = null;
        string? approvalStatus = null;
        bool idVerified = false;

        if (User.Identity?.IsAuthenticated == true)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser != null)
            {
                approvalStatus = currentUser.ApprovalStatus;
                idVerified = currentUser.IdVerified;
                var existing = await _db.Enrollments
                    .Where(e => e.StudentUserId == currentUser.Id && e.CourseId == id && (e.Status == "Approved" || e.Status == "Pending"))
                    .FirstOrDefaultAsync();
                if (existing != null)
                {
                    alreadyEnrolled = true;
                    existingStatus = existing.Status;
                }
            }
        }

        return View(new CourseDetailsViewModel
        {
            ActivePromotion = promo,
            AlreadyEnrolled = alreadyEnrolled,
            ExistingEnrollmentStatus = existingStatus,
            StudentApprovalStatus = approvalStatus,
            StudentIdVerified = idVerified,
            Course = new CourseCardViewModel
            {
                Id = course.Id,
                CourseCode = course.CourseCode,
                CourseName = course.CourseName,
                ProgramTitle = course.ProgramTitle,
                Description = course.Description,
                DepartmentName = course.Department.DepartmentName,
                InstructorName = course.InstructorName,
                Classroom = course.Classroom,
                ImageUrl = course.ImageUrl,
                CreditHours = course.CreditHours,
                IsFree = course.IsFree,
                TuitionFee = course.TuitionFee,
                DiscountedFee = _workflow.ComputeDiscountedFee(course, promo),
                MaximumCapacity = course.MaximumCapacity,
                EnrolledCount = enrolledCount,
                Subjects = course.Subjects.ToList(),
                Meetings = course.Meetings.ToList()
            }
        });
    }
}

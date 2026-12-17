using CourseRegistrationSystem.Data;
using CourseRegistrationSystem.Services;
using CourseRegistrationSystem.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CourseRegistrationSystem.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly EnrollmentWorkflowService _workflow;

    public HomeController(ApplicationDbContext db, EnrollmentWorkflowService workflow)
    {
        _db = db;
        _workflow = workflow;
    }

    public async Task<IActionResult> Index()
    {
        var promo = await _workflow.GetActivePromotionAsync();
        var departments = await _db.Departments
            .Where(d => d.IsActive)
            .OrderBy(d => d.DepartmentName)
            .ToListAsync();

        var activeCourses = await _db.Courses
            .Include(c => c.Department)
            .Include(c => c.Subjects.OrderBy(s => s.ModuleOrder))
            .Include(c => c.Meetings)
            .Where(c => c.IsActive)
            .OrderBy(c => c.CourseCode)
            .ToListAsync();

        var enrollCounts = await _db.Enrollments
            .Where(e => e.Status == "Approved" || e.Status == "Pending")
            .GroupBy(e => e.CourseId)
            .Select(g => new { CourseId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CourseId, x => x.Count);

        var cards = activeCourses.Select(c => new CourseCardViewModel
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

        var totalStudents = await _db.Users.CountAsync(u => u.StudentId != null && u.IsActive);
        var activeSetting = await _db.RegistrationSettings
            .Where(s => s.IsActive)
            .OrderByDescending(s => s.Id)
            .FirstOrDefaultAsync();

        var vm = new HomeViewModel
        {
            ActiveSetting = activeSetting,
            ActivePromotion = promo,
            Departments = departments,
            AllCourses = cards,
            PreviewCourses = cards.Take(6).ToList(),
            FreeCourses = cards.Where(c => c.IsFree).ToList(),
            TotalCourses = cards.Count,
            TotalStudents = totalStudents,
            TotalDepartments = departments.Count
        };

        return View(vm);
    }

    public IActionResult Error()
    {
        return View();
    }
}

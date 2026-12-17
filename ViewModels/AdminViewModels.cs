using System.ComponentModel.DataAnnotations;
using CourseRegistrationSystem.Models;
using Microsoft.AspNetCore.Http;

namespace CourseRegistrationSystem.ViewModels;

public class DepartmentOverviewRow
{
    public Department Department { get; set; } = null!;
    public int CourseCount { get; set; }
    public int TotalCapacity { get; set; }
    public int EnrolledStudents { get; set; }
    public int AvailableSeats => Math.Max(0, TotalCapacity - EnrolledStudents);
    public int AssignedTeachers { get; set; }
}

public class AdminDashboardViewModel
{
    public string? FilterSemester { get; set; }
    public string? FilterAcademicYear { get; set; }
    public int? FilterDepartmentId { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }

    public int TotalStudents { get; set; }
    public int ActiveStudents { get; set; }
    public int PendingIdChecks { get; set; }
    public int TotalCourses { get; set; }
    public int ActiveCourses { get; set; }
    public int ActiveEnrollments { get; set; }
    public int PendingEnrollments { get; set; }
    public int UnpaidEnrollments { get; set; }
    public int TotalDepartments { get; set; }

    public List<Department> Departments { get; set; } = new();
    public List<ChartBarItem> EnrollmentByDepartment { get; set; } = new();
    public List<CourseVolumeChartItem> EnrollmentByCourse { get; set; } = new();
    public List<ChartBarItem> MonthlyActivity { get; set; } = new();
    public List<CourseCapacityChartItem> CapacityUtilization { get; set; } = new();

    public List<ApplicationUser> PendingStudents { get; set; } = new();
    public List<ApplicationUser> RecentStudents { get; set; } = new();
    public List<Course> RecentCourses { get; set; } = new();
    public List<Enrollment> RecentEnrollments { get; set; } = new();
    public List<AuditLog> RecentAlerts { get; set; } = new();
}

public class ChartBarItem
{
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
    public int Percentage { get; set; }
}

public class CourseVolumeChartItem
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Count { get; set; }
    public int WidthPercent { get; set; }
}

public class CourseCapacityChartItem
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Enrolled { get; set; }
    public int Capacity { get; set; }
    public int Percentage { get; set; }
}

public class CourseFormViewModel
{
    public int? Id { get; set; }

    [Required]
    [StringLength(24)]
    [Display(Name = "Course Code")]
    public string CourseCode { get; set; } = string.Empty;

    [Required]
    [StringLength(160)]
    [Display(Name = "Course Name")]
    public string CourseName { get; set; } = string.Empty;

    [StringLength(160)]
    [Display(Name = "Program Title")]
    public string ProgramTitle { get; set; } = string.Empty;

    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }

    [Range(1, 12)]
    [Display(Name = "Credit Hours")]
    public int CreditHours { get; set; } = 3;

    [Display(Name = "Assigned Teacher")]
    public int? TeacherId { get; set; }

    [Required]
    [Display(Name = "Instructor Name")]
    public string InstructorName { get; set; } = string.Empty;

    [Display(Name = "Assigned Classroom")]
    public int? ClassroomId { get; set; }

    [Required]
    [Display(Name = "Classroom")]
    public string Classroom { get; set; } = string.Empty;

    [Display(Name = "Course Cover Picture (PNG/JPEG/WebP, max 1MB)")]
    public IFormFile? CoverImageFile { get; set; }

    [StringLength(350)]
    [Display(Name = "Cover Image Path or Preset URL")]
    public string ImageUrl { get; set; } = "/images/course_it_systems_1797242876645.jpg";

    [Required]
    public string Semester { get; set; } = "Fall";

    [Required]
    [Display(Name = "Academic Year")]
    public string AcademicYear { get; set; } = "2026-2027";

    [Range(1, 500)]
    [Display(Name = "Maximum Capacity")]
    public int MaximumCapacity { get; set; } = 45;

    [Display(Name = "Free Course ($0 Tuition)")]
    public bool IsFree { get; set; }

    [Range(0, 50000)]
    [Display(Name = "Tuition Fee ($)")]
    public decimal TuitionFee { get; set; } = 450m;

    [Display(Name = "Registration Start")]
    [DataType(DataType.Date)]
    public DateTime RegistrationStartDate { get; set; } = DateTime.Today;

    [Display(Name = "Registration Deadline")]
    [DataType(DataType.Date)]
    public DateTime RegistrationEndDate { get; set; } = DateTime.Today.AddMonths(2);

    public bool IsActive { get; set; } = true;

    // Quick schedule input on create/edit
    [Display(Name = "Schedule Day")]
    public string MeetingDay { get; set; } = "Monday";

    [Display(Name = "Start Time")]
    public string MeetingStart { get; set; } = "08:30";

    [Display(Name = "End Time")]
    public string MeetingEnd { get; set; } = "11:30";
}

public class StudentFormViewModel
{
    public string? Id { get; set; }
    public string? GeneratedStudentId { get; set; }

    [Required]
    [StringLength(100)]
    [Display(Name = "Legal First Name")]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [Display(Name = "Legal Last Name")]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [StringLength(64)]
    [Display(Name = "National ID / Passport #")]
    public string NationalIdNumber { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [StringLength(40)]
    public string Phone { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }

    public string Gender { get; set; } = string.Empty;
    public string DateOfBirth { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    public string? Password { get; set; }

    [Display(Name = "Physical ID Verified at University Office")]
    public bool IdVerified { get; set; } = true;

    public bool IsActive { get; set; } = true;
}

public class StudentVerifyViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string StudentId { get; set; } = string.Empty;
    public string NationalIdNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public string DateOfBirth { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;

    [Required]
    public string ApprovalStatus { get; set; } = "Approved";

    [Display(Name = "I physically verified the student's National ID / Passport at the University Office")]
    public bool IdVerified { get; set; }

    [StringLength(500)]
    public string VerificationNotes { get; set; } = string.Empty;
}

public class TeacherFormViewModel
{
    public int? Id { get; set; }
    public string? GeneratedTeacherCode { get; set; }

    [Required]
    [StringLength(120)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [StringLength(40)]
    public string Phone { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }

    [StringLength(160)]
    public string Specialization { get; set; } = string.Empty;

    [StringLength(120)]
    [Display(Name = "Office Location")]
    public string OfficeLocation { get; set; } = string.Empty;

    [StringLength(500)]
    public string Bio { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}

public class EnrollmentPaymentViewModel
{
    public int EnrollmentId { get; set; }
    public string EnrollmentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string StudentIdCode { get; set; } = string.Empty;
    public bool StudentIdVerified { get; set; }
    public string CourseLabel { get; set; } = string.Empty;

    [Required(ErrorMessage = "Account Office Receipt # is required.")]
    [StringLength(64)]
    [Display(Name = "Account Office Receipt #")]
    public string ReceiptNumber { get; set; } = string.Empty;

    [Range(0, 50000)]
    [Display(Name = "Amount Paid ($)")]
    public decimal PaymentAmount { get; set; }

    [StringLength(400)]
    [Display(Name = "Account Office Notes")]
    public string PaymentNotes { get; set; } = string.Empty;

    [Display(Name = "Also approve this course enrollment immediately")]
    public bool AlsoApprove { get; set; } = true;
}

public class ReportFilterViewModel
{
    public string ReportType { get; set; } = "enrollments";
    public int? DepartmentId { get; set; }
    public int? CourseId { get; set; }
    public string? Semester { get; set; }
    public string? AcademicYear { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
}

public class ReportResultViewModel
{
    public string ReportType { get; set; } = "enrollments";
    public string Title { get; set; } = "Academic Report";
    public List<string> Columns { get; set; } = new();
    public List<List<string>> Rows { get; set; } = new();
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}

public class ReportsPageViewModel
{
    public ReportFilterViewModel Filter { get; set; } = new();
    public ReportResultViewModel Report { get; set; } = new();
    public List<Department> Departments { get; set; } = new();
    public List<Course> Courses { get; set; } = new();
}

public class RegistrationSettingsPageViewModel
{
    public List<RegistrationSetting> Settings { get; set; } = new();
    public int TotalRegisteredStudents { get; set; }
    public int TotalRegisteredCourses { get; set; }
    public int TotalCreditsAssigned { get; set; }
    public List<ChartBarItem> DepartmentDistribution { get; set; } = new();
    public RegistrationSettingFormViewModel Form { get; set; } = new();
}

public class RegistrationSettingFormViewModel
{
    public int? Id { get; set; }

    [Required]
    public string Semester { get; set; } = "Fall";

    [Required]
    [Display(Name = "Academic Year")]
    public string AcademicYear { get; set; } = "2026-2027";

    [Range(1, 36)]
    [Display(Name = "Max Credits Allowed")]
    public int MaxCreditsPerStudent { get; set; } = 18;

    [Display(Name = "Add/Drop & Registration Deadline")]
    [DataType(DataType.Date)]
    public DateTime AddDropDeadline { get; set; } = DateTime.Today.AddMonths(2);

    [Display(Name = "Registration Currently Open")]
    public bool RegistrationOpen { get; set; } = true;

    [Display(Name = "Set as Active Policy for This Term")]
    public bool IsActive { get; set; } = true;
}

public class AnnouncementsPageViewModel
{
    public List<Announcement> Announcements { get; set; } = new();
    public List<Promotion> Promotions { get; set; } = new();
}

public class UserAccountListItem
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = "Student";
    public string? StudentId { get; set; }
    public string DepartmentName { get; set; } = "Unassigned";
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UsersManagementViewModel
{
    public List<UserAccountListItem> Users { get; set; } = new();
    public List<AuditLog> AuditLogs { get; set; } = new();
    public List<Department> Departments { get; set; } = new();
    public CreateUserAccountViewModel NewUser { get; set; } = new();
}

public class CreateUserAccountViewModel
{
    [Required]
    [StringLength(100)]
    [Display(Name = "First Name")]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [Display(Name = "Last Name")]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = "Admin";

    public string Phone { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 6)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
}

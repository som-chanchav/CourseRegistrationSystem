using CourseRegistrationSystem.Models;

namespace CourseRegistrationSystem.ViewModels;

public class CourseCardViewModel
{
    public int Id { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string ProgramTitle { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string InstructorName { get; set; } = string.Empty;
    public string Classroom { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public int CreditHours { get; set; }
    public bool IsFree { get; set; }
    public decimal TuitionFee { get; set; }
    public decimal DiscountedFee { get; set; }
    public int MaximumCapacity { get; set; }
    public int EnrolledCount { get; set; }
    public int AvailableSeats => Math.Max(0, MaximumCapacity - EnrolledCount);
    public List<CourseSubject> Subjects { get; set; } = new();
    public List<CourseMeeting> Meetings { get; set; } = new();
}

public class HomeViewModel
{
    public RegistrationSetting? ActiveSetting { get; set; }
    public Promotion? ActivePromotion { get; set; }
    public List<Department> Departments { get; set; } = new();
    public List<CourseCardViewModel> AllCourses { get; set; } = new();
    public List<CourseCardViewModel> PreviewCourses { get; set; } = new();
    public List<CourseCardViewModel> FreeCourses { get; set; } = new();
    public int TotalCourses { get; set; }
    public int TotalStudents { get; set; }
    public int TotalDepartments { get; set; }
}

public class CatalogViewModel
{
    public Promotion? ActivePromotion { get; set; }
    public List<Department> Departments { get; set; } = new();
    public List<CourseCardViewModel> Courses { get; set; } = new();
    public string? Search { get; set; }
    public int? DepartmentId { get; set; }
    public string? Pricing { get; set; } // "free" | "paid"
    public string? ScheduleGroup { get; set; } // "weekday" | "weekend"
    public string? TimeSlot { get; set; } // "morning" | "afternoon" | "evening"
}

public class CourseDetailsViewModel
{
    public CourseCardViewModel Course { get; set; } = new();
    public Promotion? ActivePromotion { get; set; }
    public bool AlreadyEnrolled { get; set; }
    public string? ExistingEnrollmentStatus { get; set; }
    public string? StudentApprovalStatus { get; set; }
    public bool StudentIdVerified { get; set; }
}

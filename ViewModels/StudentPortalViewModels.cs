using CourseRegistrationSystem.Models;

namespace CourseRegistrationSystem.ViewModels;

public class StudentDashboardViewModel
{
    public ApplicationUser Student { get; set; } = null!;
    public string CurrentTermLabel { get; set; } = "Fall 2026-2027";
    public int AvailableCourses { get; set; }
    public int MyRegisteredCourses { get; set; }
    public int TotalRegisteredCredits { get; set; }
    public int MaxCredits { get; set; } = 18;
    public int PendingEnrollments { get; set; }
    public int UnpaidEnrollments { get; set; }
    public List<Enrollment> MyEnrollments { get; set; } = new();
    public List<UpcomingMeetingRow> UpcomingClasses { get; set; } = new();
    public List<CourseCardViewModel> RecentlyAddedCourses { get; set; } = new();
    public List<Announcement> Announcements { get; set; } = new();
}

public class UpcomingMeetingRow
{
    public int CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string DayOfWeekName { get; set; } = string.Empty;
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public string Classroom { get; set; } = string.Empty;
}

public class StudentHistoryViewModel
{
    public List<Enrollment> Enrollments { get; set; } = new();
    public string? Semester { get; set; }
    public string? AcademicYear { get; set; }
    public string? Status { get; set; }
}

public class StudentSummaryViewModel
{
    public ApplicationUser Student { get; set; } = null!;
    public List<Enrollment> Enrollments { get; set; } = new();
    public int TotalActiveCredits { get; set; }
    public int MaxCredits { get; set; } = 18;
    public decimal TotalPaidAmount { get; set; }
    public decimal TotalUnpaidAmount { get; set; }
}

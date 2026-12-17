using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CourseRegistrationSystem.Models;

public class Department
{
    public int Id { get; set; }

    [Required]
    [StringLength(16)]
    public string DepartmentCode { get; set; } = string.Empty;

    [Required]
    [StringLength(120)]
    public string DepartmentName { get; set; } = string.Empty;

    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Course> Courses { get; set; } = new List<Course>();
    public ICollection<Teacher> Teachers { get; set; } = new List<Teacher>();
    public ICollection<ApplicationUser> Students { get; set; } = new List<ApplicationUser>();
}

public class Teacher
{
    public int Id { get; set; }

    /// <summary>
    /// Server-generated Faculty Teacher ID (e.g. TCH-101).
    /// </summary>
    [Required]
    [StringLength(32)]
    public string TeacherCode { get; set; } = string.Empty;

    [Required]
    [StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [StringLength(40)]
    public string Phone { get; set; } = string.Empty;

    [Required]
    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    [StringLength(160)]
    public string Specialization { get; set; } = string.Empty;

    [StringLength(120)]
    public string OfficeLocation { get; set; } = string.Empty;

    [StringLength(500)]
    public string Bio { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Course> Courses { get; set; } = new List<Course>();
}

public class Classroom
{
    public int Id { get; set; }

    [Required]
    [StringLength(24)]
    public string RoomCode { get; set; } = string.Empty;

    [Required]
    [StringLength(120)]
    public string RoomName { get; set; } = string.Empty;

    [Required]
    [StringLength(120)]
    public string Building { get; set; } = string.Empty;

    [StringLength(40)]
    public string Floor { get; set; } = string.Empty;

    [Range(1, 500)]
    public int Capacity { get; set; } = 40;

    [StringLength(40)]
    public string RoomType { get; set; } = "Lecture Hall";

    [StringLength(250)]
    public string Equipment { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Course> Courses { get; set; } = new List<Course>();
}

public class Course
{
    public int Id { get; set; }

    [Required]
    [StringLength(24)]
    public string CourseCode { get; set; } = string.Empty;

    [Required]
    [StringLength(160)]
    public string CourseName { get; set; } = string.Empty;

    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [StringLength(160)]
    public string ProgramTitle { get; set; } = string.Empty;

    [Required]
    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    [Range(1, 12)]
    public int CreditHours { get; set; } = 3;

    public int? TeacherId { get; set; }
    public Teacher? Teacher { get; set; }

    [Required]
    [StringLength(120)]
    public string InstructorName { get; set; } = string.Empty;

    public int? ClassroomId { get; set; }
    public Classroom? ClassroomEntity { get; set; }

    [Required]
    [StringLength(120)]
    public string Classroom { get; set; } = string.Empty;

    [StringLength(350)]
    public string ImageUrl { get; set; } = string.Empty;

    [Required]
    [StringLength(40)]
    public string Semester { get; set; } = "Fall";

    [Required]
    [StringLength(40)]
    public string AcademicYear { get; set; } = "2026-2027";

    [Range(1, 500)]
    public int MaximumCapacity { get; set; } = 45;

    public bool IsFree { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    [Range(0, 50000)]
    public decimal TuitionFee { get; set; } = 450m;

    public DateTime RegistrationStartDate { get; set; } = DateTime.UtcNow.AddDays(-7);
    public DateTime RegistrationEndDate { get; set; } = DateTime.UtcNow.AddMonths(3);

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<CourseSubject> Subjects { get; set; } = new List<CourseSubject>();
    public ICollection<CourseMeeting> Meetings { get; set; } = new List<CourseMeeting>();
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}

public class CourseSubject
{
    public int Id { get; set; }

    [Required]
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public int ModuleOrder { get; set; } = 1;

    [StringLength(24)]
    public string SubjectCode { get; set; } = string.Empty;

    [Required]
    [StringLength(160)]
    public string SubjectTitle { get; set; } = string.Empty;

    [StringLength(500)]
    public string TopicsCovered { get; set; } = string.Empty;

    [Range(1, 200)]
    public int HoursCount { get; set; } = 10;
}

public class CourseMeeting
{
    public int Id { get; set; }

    [Required]
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;

    /// <summary>
    /// Monday .. Sunday
    /// </summary>
    [Required]
    [StringLength(20)]
    public string DayOfWeekName { get; set; } = "Monday";

    /// <summary>
    /// HH:mm (24h), e.g. 08:30
    /// </summary>
    [Required]
    [StringLength(10)]
    public string StartTime { get; set; } = "08:30";

    /// <summary>
    /// HH:mm (24h), e.g. 11:30
    /// </summary>
    [Required]
    [StringLength(10)]
    public string EndTime { get; set; } = "11:30";

    [StringLength(120)]
    public string Classroom { get; set; } = string.Empty;

    [NotMapped]
    public string ScheduleGroup =>
        DayOfWeekName is "Saturday" or "Sunday" ? "Weekend" : "Weekday";

    [NotMapped]
    public string TimeSlotLabel
    {
        get
        {
            if (int.TryParse(StartTime.Split(':')[0], out var hour))
            {
                if (hour < 12) return "Morning";
                if (hour < 17) return "Afternoon";
                return "Evening";
            }
            return "Morning";
        }
    }
}

public class Enrollment
{
    public int Id { get; set; }

    [Required]
    [StringLength(40)]
    public string EnrollmentCode { get; set; } = string.Empty;

    [Required]
    public string StudentUserId { get; set; } = string.Empty;
    public ApplicationUser Student { get; set; } = null!;

    [Required]
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;

    /// <summary>
    /// Pending, Approved, Rejected, Cancelled
    /// </summary>
    [Required]
    [StringLength(20)]
    public string Status { get; set; } = "Pending";

    /// <summary>
    /// Unpaid, Paid, Waived
    /// </summary>
    [Required]
    [StringLength(20)]
    public string PaymentStatus { get; set; } = "Unpaid";

    [Column(TypeName = "decimal(10,2)")]
    public decimal PaymentAmount { get; set; }

    public DateTime? PaymentDeadline { get; set; }

    [StringLength(64)]
    public string PaymentReceiptNumber { get; set; } = string.Empty;

    public DateTime? PaymentVerifiedAt { get; set; }

    [StringLength(400)]
    public string PaymentNotes { get; set; } = string.Empty;

    public DateTime EnrollmentDate { get; set; } = DateTime.UtcNow;
    public DateTime? CancellationDate { get; set; }

    [StringLength(300)]
    public string Notes { get; set; } = string.Empty;
}

public class Promotion
{
    public int Id { get; set; }

    [Required]
    [StringLength(140)]
    public string Title { get; set; } = string.Empty;

    [StringLength(180)]
    public string Headline { get; set; } = string.Empty;

    [StringLength(40)]
    public string PromoCode { get; set; } = string.Empty;

    [Range(0, 90)]
    public int DiscountPercent { get; set; } = 20;

    [StringLength(160)]
    public string AppliesTo { get; set; } = "All Paid Degree & IT Programs";

    [StringLength(400)]
    public string Description { get; set; } = string.Empty;

    public DateTime StartDate { get; set; } = DateTime.UtcNow.AddDays(-10);
    public DateTime EndDate { get; set; } = DateTime.UtcNow.AddDays(45);

    public bool IsActive { get; set; } = true;
}

public class Announcement
{
    public int Id { get; set; }

    [Required]
    [StringLength(160)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(2000)]
    public string Content { get; set; } = string.Empty;

    public DateTime? ExpiryDate { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class RegistrationSetting
{
    public int Id { get; set; }

    [Required]
    [StringLength(40)]
    public string Semester { get; set; } = "Fall";

    [Required]
    [StringLength(40)]
    public string AcademicYear { get; set; } = "2026-2027";

    [Range(1, 36)]
    public int MaxCreditsPerStudent { get; set; } = 18;

    public bool RegistrationOpen { get; set; } = true;
    public DateTime AddDropDeadline { get; set; } = DateTime.UtcNow.AddMonths(2);
    public bool IsActive { get; set; } = true;
}

public class AuditLog
{
    public int Id { get; set; }

    [Required]
    [StringLength(60)]
    public string EventType { get; set; } = string.Empty;

    [StringLength(100)]
    public string TargetType { get; set; } = string.Empty;

    [StringLength(100)]
    public string TargetId { get; set; } = string.Empty;

    [StringLength(500)]
    public string Details { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

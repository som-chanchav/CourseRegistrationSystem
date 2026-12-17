using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace CourseRegistrationSystem.Models;

public class ApplicationUser : IdentityUser
{
    [Required]
    [StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    /// <summary>
    /// Server-generated Student ID (e.g. STU-2026-001). Null for Admin accounts.
    /// </summary>
    [StringLength(32)]
    public string? StudentId { get; set; }

    [StringLength(64)]
    public string NationalIdNumber { get; set; } = string.Empty;

    [StringLength(40)]
    public string Phone { get; set; } = string.Empty;

    [StringLength(30)]
    public string Gender { get; set; } = string.Empty;

    [StringLength(20)]
    public string DateOfBirth { get; set; } = string.Empty;

    [StringLength(250)]
    public string Address { get; set; } = string.Empty;

    [StringLength(300)]
    public string ProfileImagePath { get; set; } = string.Empty;

    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }

    /// <summary>
    /// Pending, Approved, Rejected
    /// </summary>
    [Required]
    [StringLength(20)]
    public string ApprovalStatus { get; set; } = "Approved";

    public bool IdVerified { get; set; }

    [StringLength(20)]
    public string RegistrationChannel { get; set; } = "Online";

    public DateTime? VerifiedAt { get; set; }

    [StringLength(500)]
    public string VerificationNotes { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}

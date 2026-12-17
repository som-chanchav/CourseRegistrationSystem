using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace CourseRegistrationSystem.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid university email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Legal first name is required.")]
    [StringLength(100)]
    [Display(Name = "Legal First Name")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Legal last name is required.")]
    [StringLength(100)]
    [Display(Name = "Legal Last Name")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "National ID / Passport # is required.")]
    [StringLength(64)]
    [Display(Name = "National ID / Passport #")]
    public string NationalIdNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Department is required.")]
    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [StringLength(40)]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Gender is required.")]
    public string Gender { get; set; } = string.Empty;

    [Required(ErrorMessage = "Date of birth is required.")]
    [Display(Name = "Date of Birth")]
    public string DateOfBirth { get; set; } = string.Empty;

    [Required(ErrorMessage = "Residential address is required.")]
    [StringLength(250)]
    [Display(Name = "Residential Address")]
    public string Address { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [Compare("Password", ErrorMessage = "Passwords do not match.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm Password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class ProfileViewModel
{
    [Required]
    [StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    [StringLength(40)]
    public string Phone { get; set; } = string.Empty;

    [StringLength(30)]
    public string Gender { get; set; } = string.Empty;

    [StringLength(20)]
    public string DateOfBirth { get; set; } = string.Empty;

    [StringLength(250)]
    public string Address { get; set; } = string.Empty;

    [Display(Name = "Profile Picture (PNG/JPEG/WebP, max 1MB)")]
    public IFormFile? ProfileImageFile { get; set; }

    // Read-only display properties
    public string Email { get; set; } = string.Empty;
    public string? StudentId { get; set; }
    public string NationalIdNumber { get; set; } = string.Empty;
    public string ProfileImagePath { get; set; } = string.Empty;
    public string ApprovalStatus { get; set; } = string.Empty;
    public bool IdVerified { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
}

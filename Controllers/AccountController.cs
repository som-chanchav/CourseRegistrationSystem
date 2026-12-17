using CourseRegistrationSystem.Data;
using CourseRegistrationSystem.Models;
using CourseRegistrationSystem.Services;
using CourseRegistrationSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CourseRegistrationSystem.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationDbContext _db;
    private readonly IdGeneratorService _idGenerator;
    private readonly IWebHostEnvironment _env;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext db,
        IdGeneratorService idGenerator,
        IWebHostEnvironment env)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
        _idGenerator = idGenerator;
        _env = env;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email.Trim().ToLowerInvariant());
        if (user == null || !user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or inactive account.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: false);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        if (await _userManager.IsInRoleAsync(user, "Admin"))
            return RedirectToAction("Dashboard", "Admin");

        return RedirectToAction("Dashboard", "Enrollments");
    }

    [HttpGet]
    public async Task<IActionResult> Register()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        ViewBag.Departments = await _db.Departments.Where(d => d.IsActive).OrderBy(d => d.DepartmentName).ToListAsync();
        return View(new RegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        ViewBag.Departments = await _db.Departments.Where(d => d.IsActive).OrderBy(d => d.DepartmentName).ToListAsync();
        if (!ModelState.IsValid) return View(model);

        var email = model.Email.Trim().ToLowerInvariant();
        if (await _userManager.FindByEmailAsync(email) != null)
        {
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
            return View(model);
        }

        var generatedStudentId = await _idGenerator.GenerateNextStudentIdAsync();

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            StudentId = generatedStudentId,
            NationalIdNumber = model.NationalIdNumber.Trim().ToUpperInvariant(),
            Phone = model.Phone.Trim(),
            Gender = model.Gender.Trim(),
            DateOfBirth = model.DateOfBirth.Trim(),
            Address = model.Address.Trim(),
            DepartmentId = model.DepartmentId,
            ApprovalStatus = "Pending",
            IdVerified = false,
            RegistrationChannel = "Online",
            VerificationNotes = "Awaiting physical ID verification at University Office.",
            IsActive = true
        };

        var createResult = await _userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            foreach (var err in createResult.Errors)
                ModelState.AddModelError(string.Empty, err.Description);
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, "Student");

        _db.AuditLogs.Add(new AuditLog
        {
            EventType = "STUDENT_REGISTRATION_PENDING",
            TargetType = "Student",
            TargetId = generatedStudentId,
            Details = $"New online registration: {user.FirstName} {user.LastName} ({generatedStudentId}, ID #{user.NationalIdNumber}). Awaiting University Office ID check."
        });
        await _db.SaveChangesAsync();

        TempData["GeneratedStudentId"] = generatedStudentId;
        TempData["NationalIdNumber"] = user.NationalIdNumber;
        TempData["StudentFullName"] = $"{user.FirstName} {user.LastName}";
        return RedirectToAction(nameof(RegistrationSuccess));
    }

    [HttpGet]
    public IActionResult RegistrationSuccess()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await _db.Users
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.Id == _userManager.GetUserId(User));
        if (user == null) return RedirectToAction(nameof(Login));

        return View(new ProfileViewModel
        {
            FirstName = user.FirstName,
            LastName = user.LastName,
            Phone = user.Phone,
            Gender = user.Gender,
            DateOfBirth = user.DateOfBirth,
            Address = user.Address,
            Email = user.Email ?? "",
            StudentId = user.StudentId,
            NationalIdNumber = user.NationalIdNumber,
            ProfileImagePath = user.ProfileImagePath,
            ApprovalStatus = user.ApprovalStatus,
            IdVerified = user.IdVerified,
            DepartmentName = user.Department?.DepartmentName ?? "Registrar Office"
        });
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var user = await _db.Users
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.Id == _userManager.GetUserId(User));
        if (user == null) return RedirectToAction(nameof(Login));

        model.Email = user.Email ?? "";
        model.StudentId = user.StudentId;
        model.NationalIdNumber = user.NationalIdNumber;
        model.ProfileImagePath = user.ProfileImagePath;
        model.ApprovalStatus = user.ApprovalStatus;
        model.IdVerified = user.IdVerified;
        model.DepartmentName = user.Department?.DepartmentName ?? "Registrar Office";

        if (!ModelState.IsValid) return View(model);

        if (model.ProfileImageFile != null && model.ProfileImageFile.Length > 0)
        {
            var ext = Path.GetExtension(model.ProfileImageFile.FileName).ToLowerInvariant();
            if (ext is not (".png" or ".jpg" or ".jpeg" or ".webp") || model.ProfileImageFile.Length > 1024 * 1024)
            {
                ModelState.AddModelError(nameof(model.ProfileImageFile), "Profile image must be PNG, JPEG, or WebP under 1MB.");
                return View(model);
            }

            var uploadDir = Path.Combine(_env.WebRootPath, "uploads", "profiles");
            Directory.CreateDirectory(uploadDir);
            var safeFileName = $"{Guid.NewGuid():N}{ext}";
            var fullPath = Path.GetFullPath(Path.Combine(uploadDir, safeFileName));
            if (fullPath.StartsWith(Path.GetFullPath(uploadDir) + Path.DirectorySeparatorChar))
            {
                await using var stream = new FileStream(fullPath, FileMode.Create);
                await model.ProfileImageFile.CopyToAsync(stream);
                user.ProfileImagePath = $"/uploads/profiles/{safeFileName}";
            }
        }

        user.FirstName = model.FirstName.Trim();
        user.LastName = model.LastName.Trim();
        user.Phone = model.Phone.Trim();
        user.Gender = model.Gender.Trim();
        user.DateOfBirth = model.DateOfBirth.Trim();
        user.Address = model.Address.Trim();

        await _userManager.UpdateAsync(user);
        TempData["SuccessMessage"] = "Profile updated successfully.";
        return RedirectToAction(nameof(Profile));
    }

    public IActionResult AccessDenied()
    {
        return View();
    }
}

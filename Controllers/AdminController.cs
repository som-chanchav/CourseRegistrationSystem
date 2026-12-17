using CourseRegistrationSystem.Data;
using CourseRegistrationSystem.Models;
using CourseRegistrationSystem.Services;
using CourseRegistrationSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CourseRegistrationSystem.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IdGeneratorService _idGenerator;
    private readonly EnrollmentWorkflowService _workflow;
    private readonly ReportService _reports;
    private readonly IWebHostEnvironment _env;

    public AdminController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IdGeneratorService idGenerator,
        EnrollmentWorkflowService workflow,
        ReportService reports,
        IWebHostEnvironment env)
    {
        _db = db;
        _userManager = userManager;
        _idGenerator = idGenerator;
        _workflow = workflow;
        _reports = reports;
        _env = env;
    }

    public async Task<IActionResult> Dashboard(
        string? semester,
        string? academicYear,
        int? departmentId,
        DateTime? dateFrom,
        DateTime? dateTo)
    {
        var departments = await _db.Departments.Where(d => d.IsActive).OrderBy(d => d.DepartmentName).ToListAsync();

        var courseQuery = _db.Courses.Include(c => c.Department).AsQueryable();
        if (!string.IsNullOrEmpty(semester)) courseQuery = courseQuery.Where(c => c.Semester == semester);
        if (!string.IsNullOrEmpty(academicYear)) courseQuery = courseQuery.Where(c => c.AcademicYear == academicYear);
        if (departmentId.HasValue) courseQuery = courseQuery.Where(c => c.DepartmentId == departmentId.Value);

        var filteredCourses = await courseQuery.OrderBy(c => c.CourseCode).ToListAsync();

        var enrollQuery = _db.Enrollments
            .Include(e => e.Student)
            .Include(e => e.Course).ThenInclude(c => c.Department)
            .AsQueryable();

        if (!string.IsNullOrEmpty(semester)) enrollQuery = enrollQuery.Where(e => e.Course.Semester == semester);
        if (!string.IsNullOrEmpty(academicYear)) enrollQuery = enrollQuery.Where(e => e.Course.AcademicYear == academicYear);
        if (departmentId.HasValue) enrollQuery = enrollQuery.Where(e => e.Course.DepartmentId == departmentId.Value);
        if (dateFrom.HasValue) enrollQuery = enrollQuery.Where(e => e.EnrollmentDate >= dateFrom.Value);
        if (dateTo.HasValue) enrollQuery = enrollQuery.Where(e => e.EnrollmentDate <= dateTo.Value.AddDays(1));

        var filteredEnrollments = await enrollQuery.OrderByDescending(e => e.EnrollmentDate).ToListAsync();
        var activeEnrollments = filteredEnrollments.Where(e => e.Status == "Approved" || e.Status == "Pending").ToList();

        var byDept = activeEnrollments
            .GroupBy(e => e.Course.Department.DepartmentName)
            .Select(g => new { Label = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToList();
        var totalDeptCount = Math.Max(1, byDept.Sum(x => x.Count));

        var byCourse = filteredCourses
            .Select(c => new
            {
                c.CourseCode,
                c.CourseName,
                Count = activeEnrollments.Count(e => e.CourseId == c.Id),
                c.MaximumCapacity
            })
            .OrderByDescending(x => x.Count)
            .Take(6)
            .ToList();
        var maxCourseCount = Math.Max(1, byCourse.Any() ? byCourse.Max(x => x.Count) : 1);

        var monthly = filteredEnrollments
            .GroupBy(e => e.EnrollmentDate.ToString("yyyy-MM"))
            .OrderBy(g => g.Key)
            .Select(g => new { Label = g.Key, Count = g.Count() })
            .ToList();
        var maxMonthCount = Math.Max(1, monthly.Any() ? monthly.Max(x => x.Count) : 1);

        var vm = new AdminDashboardViewModel
        {
            FilterSemester = semester,
            FilterAcademicYear = academicYear,
            FilterDepartmentId = departmentId,
            DateFrom = dateFrom,
            DateTo = dateTo,

            TotalStudents = await _db.Users.CountAsync(u => u.StudentId != null),
            ActiveStudents = await _db.Users.CountAsync(u => u.StudentId != null && u.IsActive),
            PendingIdChecks = await _db.Users.CountAsync(u => u.StudentId != null && (u.ApprovalStatus == "Pending" || !u.IdVerified)),
            TotalCourses = filteredCourses.Count,
            ActiveCourses = filteredCourses.Count(c => c.IsActive),
            ActiveEnrollments = activeEnrollments.Count,
            PendingEnrollments = filteredEnrollments.Count(e => e.Status == "Pending"),
            UnpaidEnrollments = filteredEnrollments.Count(e => e.Status == "Pending" && e.PaymentStatus == "Unpaid"),
            TotalDepartments = departments.Count,

            Departments = departments,
            EnrollmentByDepartment = byDept.Select(x => new ChartBarItem
            {
                Label = x.Label,
                Count = x.Count,
                Percentage = (int)Math.Round(x.Count * 100.0 / totalDeptCount)
            }).ToList(),
            EnrollmentByCourse = byCourse.Select(x => new CourseVolumeChartItem
            {
                Code = x.CourseCode,
                Name = x.CourseName,
                Count = x.Count,
                WidthPercent = x.Count == 0 ? 0 : Math.Max(6, (int)Math.Round(x.Count * 100.0 / maxCourseCount))
            }).ToList(),
            MonthlyActivity = monthly.Select(x => new ChartBarItem
            {
                Label = x.Label,
                Count = x.Count,
                Percentage = Math.Max(10, (int)Math.Round(x.Count * 100.0 / maxMonthCount))
            }).ToList(),
            CapacityUtilization = byCourse.Select(x => new CourseCapacityChartItem
            {
                Code = x.CourseCode,
                Name = x.CourseName,
                Enrolled = x.Count,
                Capacity = x.MaximumCapacity,
                Percentage = x.MaximumCapacity > 0 ? Math.Min(100, (int)Math.Round(x.Count * 100.0 / x.MaximumCapacity)) : 0
            }).ToList(),

            PendingStudents = await _db.Users
                .Include(u => u.Department)
                .Where(u => u.StudentId != null && (u.ApprovalStatus == "Pending" || !u.IdVerified))
                .OrderByDescending(u => u.CreatedAt)
                .Take(10)
                .ToListAsync(),
            RecentStudents = await _db.Users
                .Include(u => u.Department)
                .Where(u => u.StudentId != null)
                .OrderByDescending(u => u.CreatedAt)
                .Take(5)
                .ToListAsync(),
            RecentCourses = filteredCourses.OrderByDescending(c => c.CreatedAt).Take(5).ToList(),
            RecentEnrollments = filteredEnrollments.Take(8).ToList(),
            RecentAlerts = await _db.AuditLogs
                .OrderByDescending(a => a.CreatedAt)
                .Take(8)
                .ToListAsync()
        };

        return View(vm);
    }

    // ─── DEPARTMENTS (with Class, Student & Available Seat Overview) ────────

    public async Task<IActionResult> Departments()
    {
        var depts = await _db.Departments
            .Include(d => d.Courses)
            .Include(d => d.Teachers)
            .OrderBy(d => d.DepartmentName)
            .ToListAsync();

        var enrollByCourse = await _db.Enrollments
            .Where(e => e.Status == "Approved" || e.Status == "Pending")
            .GroupBy(e => e.CourseId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        var rows = depts.Select(d => new DepartmentOverviewRow
        {
            Department = d,
            CourseCount = d.Courses.Count(c => c.IsActive),
            TotalCapacity = d.Courses.Where(c => c.IsActive).Sum(c => c.MaximumCapacity),
            EnrolledStudents = d.Courses.Where(c => c.IsActive).Sum(c => enrollByCourse.GetValueOrDefault(c.Id, 0)),
            AssignedTeachers = d.Teachers.Count(t => t.IsActive)
        }).ToList();

        return View(rows);
    }

    [HttpGet]
    public IActionResult DepartmentForm(int? id)
    {
        if (id == null) return View(new Department());
        var dept = _db.Departments.Find(id.Value);
        if (dept == null) return NotFound();
        return View(dept);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DepartmentForm(Department model)
    {
        if (!ModelState.IsValid) return View(model);

        model.DepartmentCode = model.DepartmentCode.Trim().ToUpperInvariant();
        if (model.Id == 0)
        {
            _db.Departments.Add(model);
        }
        else
        {
            var existing = await _db.Departments.FindAsync(model.Id);
            if (existing == null) return NotFound();
            existing.DepartmentCode = model.DepartmentCode;
            existing.DepartmentName = model.DepartmentName.Trim();
            existing.Description = model.Description.Trim();
            existing.IsActive = model.IsActive;
        }
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Department saved.";
        return RedirectToAction(nameof(Departments));
    }

    // ─── COURSES (CRUD + Cover Picture Upload + Program Subjects + Schedule) ─

    public async Task<IActionResult> Courses()
    {
        var courses = await _db.Courses
            .Include(c => c.Department)
            .Include(c => c.Subjects)
            .Include(c => c.Meetings)
            .OrderBy(c => c.CourseCode)
            .ToListAsync();

        var counts = await _db.Enrollments
            .Where(e => e.Status == "Approved" || e.Status == "Pending")
            .GroupBy(e => e.CourseId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        ViewBag.EnrollCounts = counts;
        return View(courses);
    }

    [HttpGet]
    public async Task<IActionResult> CourseForm(int? id)
    {
        await PopulateCourseDropdownsAsync();
        if (id == null) return View(new CourseFormViewModel());

        var course = await _db.Courses.Include(c => c.Meetings).FirstOrDefaultAsync(c => c.Id == id.Value);
        if (course == null) return NotFound();

        var firstMeeting = course.Meetings.FirstOrDefault();
        return View(new CourseFormViewModel
        {
            Id = course.Id,
            CourseCode = course.CourseCode,
            CourseName = course.CourseName,
            ProgramTitle = course.ProgramTitle,
            Description = course.Description,
            DepartmentId = course.DepartmentId,
            CreditHours = course.CreditHours,
            TeacherId = course.TeacherId,
            InstructorName = course.InstructorName,
            ClassroomId = course.ClassroomId,
            Classroom = course.Classroom,
            ImageUrl = course.ImageUrl,
            Semester = course.Semester,
            AcademicYear = course.AcademicYear,
            MaximumCapacity = course.MaximumCapacity,
            IsFree = course.IsFree,
            TuitionFee = course.TuitionFee,
            RegistrationStartDate = course.RegistrationStartDate,
            RegistrationEndDate = course.RegistrationEndDate,
            IsActive = course.IsActive,
            MeetingDay = firstMeeting?.DayOfWeekName ?? "Monday",
            MeetingStart = firstMeeting?.StartTime ?? "08:30",
            MeetingEnd = firstMeeting?.EndTime ?? "11:30"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CourseForm(CourseFormViewModel model)
    {
        await PopulateCourseDropdownsAsync();

        if (model.TeacherId.HasValue)
        {
            var t = await _db.Teachers.FindAsync(model.TeacherId.Value);
            if (t != null) model.InstructorName = t.FullName;
        }
        if (model.ClassroomId.HasValue)
        {
            var r = await _db.Classrooms.FindAsync(model.ClassroomId.Value);
            if (r != null) model.Classroom = r.RoomName;
        }

        if (!ModelState.IsValid) return View(model);

        string resolvedImage = model.ImageUrl.Trim();
        if (model.CoverImageFile != null && model.CoverImageFile.Length > 0)
        {
            var ext = Path.GetExtension(model.CoverImageFile.FileName).ToLowerInvariant();
            if (ext is not (".png" or ".jpg" or ".jpeg" or ".webp") || model.CoverImageFile.Length > 1024 * 1024)
            {
                ModelState.AddModelError(nameof(model.CoverImageFile), "Cover picture must be PNG, JPEG, or WebP under 1MB.");
                return View(model);
            }

            var uploadDir = Path.Combine(_env.WebRootPath, "uploads", "courses");
            Directory.CreateDirectory(uploadDir);
            var safeFileName = $"{Guid.NewGuid():N}{ext}";
            var fullPath = Path.GetFullPath(Path.Combine(uploadDir, safeFileName));
            if (fullPath.StartsWith(Path.GetFullPath(uploadDir) + Path.DirectorySeparatorChar))
            {
                await using var stream = new FileStream(fullPath, FileMode.Create);
                await model.CoverImageFile.CopyToAsync(stream);
                resolvedImage = $"/uploads/courses/{safeFileName}";
            }
        }

        if (model.Id == null)
        {
            var course = new Course
            {
                CourseCode = model.CourseCode.Trim().ToUpperInvariant(),
                CourseName = model.CourseName.Trim(),
                ProgramTitle = model.ProgramTitle.Trim(),
                Description = model.Description.Trim(),
                DepartmentId = model.DepartmentId,
                CreditHours = model.CreditHours,
                TeacherId = model.TeacherId,
                InstructorName = model.InstructorName.Trim(),
                ClassroomId = model.ClassroomId,
                Classroom = model.Classroom.Trim(),
                ImageUrl = resolvedImage,
                Semester = model.Semester,
                AcademicYear = model.AcademicYear,
                MaximumCapacity = model.MaximumCapacity,
                IsFree = model.IsFree,
                TuitionFee = model.IsFree ? 0m : model.TuitionFee,
                RegistrationStartDate = model.RegistrationStartDate,
                RegistrationEndDate = model.RegistrationEndDate,
                IsActive = model.IsActive
            };
            course.Meetings.Add(new CourseMeeting
            {
                DayOfWeekName = model.MeetingDay,
                StartTime = model.MeetingStart,
                EndTime = model.MeetingEnd,
                Classroom = course.Classroom
            });
            _db.Courses.Add(course);
        }
        else
        {
            var existing = await _db.Courses.Include(c => c.Meetings).FirstOrDefaultAsync(c => c.Id == model.Id.Value);
            if (existing == null) return NotFound();

            existing.CourseCode = model.CourseCode.Trim().ToUpperInvariant();
            existing.CourseName = model.CourseName.Trim();
            existing.ProgramTitle = model.ProgramTitle.Trim();
            existing.Description = model.Description.Trim();
            existing.DepartmentId = model.DepartmentId;
            existing.CreditHours = model.CreditHours;
            existing.TeacherId = model.TeacherId;
            existing.InstructorName = model.InstructorName.Trim();
            existing.ClassroomId = model.ClassroomId;
            existing.Classroom = model.Classroom.Trim();
            existing.ImageUrl = resolvedImage;
            existing.Semester = model.Semester;
            existing.AcademicYear = model.AcademicYear;
            existing.MaximumCapacity = model.MaximumCapacity;
            existing.IsFree = model.IsFree;
            existing.TuitionFee = model.IsFree ? 0m : model.TuitionFee;
            existing.RegistrationStartDate = model.RegistrationStartDate;
            existing.RegistrationEndDate = model.RegistrationEndDate;
            existing.IsActive = model.IsActive;
        }

        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Course saved successfully.";
        return RedirectToAction(nameof(Courses));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSubject(int courseId, string subjectCode, string subjectTitle, string topicsCovered, int hoursCount = 10)
    {
        if (string.IsNullOrWhiteSpace(subjectTitle))
        {
            TempData["ErrorMessage"] = "Subject title is required.";
            return RedirectToAction(nameof(Courses));
        }
        var maxOrder = await _db.CourseSubjects.Where(s => s.CourseId == courseId).MaxAsync(s => (int?)s.ModuleOrder) ?? 0;
        _db.CourseSubjects.Add(new CourseSubject
        {
            CourseId = courseId,
            ModuleOrder = maxOrder + 1,
            SubjectCode = subjectCode?.Trim().ToUpperInvariant() ?? "",
            SubjectTitle = subjectTitle.Trim(),
            TopicsCovered = topicsCovered?.Trim() ?? "",
            HoursCount = Math.Max(1, hoursCount)
        });
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Program subject added to course.";
        return RedirectToAction(nameof(Courses));
    }

    // ─── TEACHERS (Auto-Generated TCH-NNN ID) ───────────────────────────────

    public async Task<IActionResult> Teachers()
    {
        var list = await _db.Teachers
            .Include(t => t.Department)
            .Include(t => t.Courses)
            .OrderBy(t => t.TeacherCode)
            .ToListAsync();
        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> TeacherForm(int? id)
    {
        ViewBag.Departments = await _db.Departments.Where(d => d.IsActive).OrderBy(d => d.DepartmentName).ToListAsync();
        if (id == null) return View(new TeacherFormViewModel());

        var teacher = await _db.Teachers.FindAsync(id.Value);
        if (teacher == null) return NotFound();

        return View(new TeacherFormViewModel
        {
            Id = teacher.Id,
            GeneratedTeacherCode = teacher.TeacherCode,
            FullName = teacher.FullName,
            Email = teacher.Email,
            Phone = teacher.Phone,
            DepartmentId = teacher.DepartmentId,
            Specialization = teacher.Specialization,
            OfficeLocation = teacher.OfficeLocation,
            Bio = teacher.Bio,
            IsActive = teacher.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TeacherForm(TeacherFormViewModel model)
    {
        ViewBag.Departments = await _db.Departments.Where(d => d.IsActive).OrderBy(d => d.DepartmentName).ToListAsync();
        if (!ModelState.IsValid) return View(model);

        if (model.Id == null)
        {
            var generatedCode = await _idGenerator.GenerateNextTeacherCodeAsync();
            _db.Teachers.Add(new Teacher
            {
                TeacherCode = generatedCode,
                FullName = model.FullName.Trim(),
                Email = model.Email.Trim().ToLowerInvariant(),
                Phone = model.Phone.Trim(),
                DepartmentId = model.DepartmentId,
                Specialization = model.Specialization.Trim(),
                OfficeLocation = model.OfficeLocation.Trim(),
                Bio = model.Bio.Trim(),
                IsActive = model.IsActive
            });
            TempData["SuccessMessage"] = $"Teacher created with generated ID {generatedCode}.";
        }
        else
        {
            var existing = await _db.Teachers.FindAsync(model.Id.Value);
            if (existing == null) return NotFound();
            existing.FullName = model.FullName.Trim();
            existing.Email = model.Email.Trim().ToLowerInvariant();
            existing.Phone = model.Phone.Trim();
            existing.DepartmentId = model.DepartmentId;
            existing.Specialization = model.Specialization.Trim();
            existing.OfficeLocation = model.OfficeLocation.Trim();
            existing.Bio = model.Bio.Trim();
            existing.IsActive = model.IsActive;
            TempData["SuccessMessage"] = $"Teacher {existing.TeacherCode} updated.";
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Teachers));
    }

    // ─── CLASSROOMS ──────────────────────────────────────────────────────────

    public async Task<IActionResult> Classrooms()
    {
        var rooms = await _db.Classrooms.Include(r => r.Courses).OrderBy(r => r.RoomCode).ToListAsync();
        return View(rooms);
    }

    [HttpGet]
    public IActionResult ClassroomForm(int? id)
    {
        if (id == null) return View(new Classroom());
        var room = _db.Classrooms.Find(id.Value);
        if (room == null) return NotFound();
        return View(room);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ClassroomForm(Classroom model)
    {
        if (!ModelState.IsValid) return View(model);
        model.RoomCode = model.RoomCode.Trim().ToUpperInvariant();
        if (model.Id == 0)
        {
            _db.Classrooms.Add(model);
        }
        else
        {
            var existing = await _db.Classrooms.FindAsync(model.Id);
            if (existing == null) return NotFound();
            existing.RoomCode = model.RoomCode;
            existing.RoomName = model.RoomName.Trim();
            existing.Building = model.Building.Trim();
            existing.Floor = model.Floor.Trim();
            existing.Capacity = model.Capacity;
            existing.RoomType = model.RoomType;
            existing.Equipment = model.Equipment.Trim();
            existing.IsActive = model.IsActive;
        }
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Classroom saved.";
        return RedirectToAction(nameof(Classrooms));
    }

    // ─── STUDENTS (Auto-Generated STU-YYYY-NNN ID & Office ID Verification) ───

    public async Task<IActionResult> Students(string? approvalStatus)
    {
        var query = _db.Users
            .Include(u => u.Department)
            .Where(u => u.StudentId != null);

        if (approvalStatus == "Pending")
            query = query.Where(u => u.ApprovalStatus == "Pending" || !u.IdVerified);
        else if (!string.IsNullOrEmpty(approvalStatus))
            query = query.Where(u => u.ApprovalStatus == approvalStatus);

        var students = await query.OrderByDescending(u => u.CreatedAt).ToListAsync();
        ViewBag.ApprovalFilter = approvalStatus;
        return View(students);
    }

    [HttpGet]
    public async Task<IActionResult> StudentForm(string? id)
    {
        ViewBag.Departments = await _db.Departments.Where(d => d.IsActive).OrderBy(d => d.DepartmentName).ToListAsync();
        if (string.IsNullOrEmpty(id)) return View(new StudentFormViewModel());

        var stu = await _db.Users.FindAsync(id);
        if (stu == null) return NotFound();

        return View(new StudentFormViewModel
        {
            Id = stu.Id,
            GeneratedStudentId = stu.StudentId,
            FirstName = stu.FirstName,
            LastName = stu.LastName,
            NationalIdNumber = stu.NationalIdNumber,
            Email = stu.Email ?? "",
            Phone = stu.Phone,
            DepartmentId = stu.DepartmentId ?? 0,
            Gender = stu.Gender,
            DateOfBirth = stu.DateOfBirth,
            Address = stu.Address,
            IdVerified = stu.IdVerified,
            IsActive = stu.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StudentForm(StudentFormViewModel model)
    {
        ViewBag.Departments = await _db.Departments.Where(d => d.IsActive).OrderBy(d => d.DepartmentName).ToListAsync();
        if (!ModelState.IsValid) return View(model);

        if (string.IsNullOrEmpty(model.Id))
        {
            var generatedStudentId = await _idGenerator.GenerateNextStudentIdAsync();
            var user = new ApplicationUser
            {
                UserName = model.Email.Trim().ToLowerInvariant(),
                Email = model.Email.Trim().ToLowerInvariant(),
                EmailConfirmed = true,
                FirstName = model.FirstName.Trim(),
                LastName = model.LastName.Trim(),
                StudentId = generatedStudentId,
                NationalIdNumber = model.NationalIdNumber.Trim().ToUpperInvariant(),
                Phone = model.Phone.Trim(),
                DepartmentId = model.DepartmentId,
                Gender = model.Gender,
                DateOfBirth = model.DateOfBirth,
                Address = model.Address,
                ApprovalStatus = model.IdVerified ? "Approved" : "Pending",
                IdVerified = model.IdVerified,
                RegistrationChannel = "Office",
                VerifiedAt = model.IdVerified ? DateTime.UtcNow : null,
                VerificationNotes = model.IdVerified ? "Verified at University Office counter." : "Awaiting ID check.",
                IsActive = model.IsActive
            };
            var res = await _userManager.CreateAsync(user, string.IsNullOrWhiteSpace(model.Password) ? "Student@123" : model.Password);
            if (!res.Succeeded)
            {
                foreach (var err in res.Errors) ModelState.AddModelError(string.Empty, err.Description);
                return View(model);
            }
            await _userManager.AddToRoleAsync(user, "Student");
            TempData["SuccessMessage"] = $"Student registered with generated ID {generatedStudentId}.";
        }
        else
        {
            var stu = await _db.Users.FindAsync(model.Id);
            if (stu == null) return NotFound();
            stu.FirstName = model.FirstName.Trim();
            stu.LastName = model.LastName.Trim();
            stu.NationalIdNumber = model.NationalIdNumber.Trim().ToUpperInvariant();
            stu.Phone = model.Phone.Trim();
            stu.DepartmentId = model.DepartmentId;
            stu.Gender = model.Gender;
            stu.DateOfBirth = model.DateOfBirth;
            stu.Address = model.Address;
            stu.IsActive = model.IsActive;
            await _userManager.UpdateAsync(stu);
            TempData["SuccessMessage"] = $"Student {stu.StudentId} updated.";
        }

        return RedirectToAction(nameof(Students));
    }

    [HttpGet]
    public async Task<IActionResult> VerifyStudent(string id)
    {
        var stu = await _db.Users.FindAsync(id);
        if (stu == null) return NotFound();

        return View(new StudentVerifyViewModel
        {
            Id = stu.Id,
            FullName = $"{stu.FirstName} {stu.LastName}",
            StudentId = stu.StudentId ?? "Pending",
            NationalIdNumber = stu.NationalIdNumber,
            Email = stu.Email ?? "",
            Gender = stu.Gender,
            DateOfBirth = stu.DateOfBirth,
            Address = stu.Address,
            ApprovalStatus = stu.ApprovalStatus == "Rejected" ? "Rejected" : "Approved",
            IdVerified = stu.IdVerified,
            VerificationNotes = stu.VerificationNotes
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyStudent(StudentVerifyViewModel model)
    {
        var stu = await _db.Users.FindAsync(model.Id);
        if (stu == null) return NotFound();

        if (model.ApprovalStatus == "Approved" && !model.IdVerified)
        {
            ModelState.AddModelError(nameof(model.IdVerified), "You must verify the student's physical ID at the University Office before approving.");
            return View(model);
        }

        stu.ApprovalStatus = model.ApprovalStatus;
        stu.IdVerified = model.ApprovalStatus == "Approved" || model.IdVerified;
        stu.VerifiedAt = model.ApprovalStatus == "Approved" ? DateTime.UtcNow : stu.VerifiedAt;
        stu.VerificationNotes = string.IsNullOrWhiteSpace(model.VerificationNotes)
            ? "Physical ID matched at University Office."
            : model.VerificationNotes.Trim();

        await _userManager.UpdateAsync(stu);
        _db.AuditLogs.Add(new AuditLog
        {
            EventType = model.ApprovalStatus == "Approved" ? "STUDENT_OFFICE_ID_VERIFIED" : "STUDENT_REJECTED",
            TargetType = "Student",
            TargetId = stu.StudentId ?? stu.Id,
            Details = $"{stu.FirstName} {stu.LastName} ({stu.StudentId}): {model.ApprovalStatus}. {stu.VerificationNotes}"
        });
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Student {stu.StudentId} marked {stu.ApprovalStatus}.";
        return RedirectToAction(nameof(Students));
    }

    // ─── ENROLLMENTS & ACCOUNT OFFICE PAYMENT VERIFICATION ──────────────────

    public async Task<IActionResult> Enrollments(string? status, string? paymentStatus)
    {
        var query = _db.Enrollments
            .Include(e => e.Student)
            .Include(e => e.Course)
            .AsQueryable();

        if (!string.IsNullOrEmpty(status)) query = query.Where(e => e.Status == status);
        if (!string.IsNullOrEmpty(paymentStatus)) query = query.Where(e => e.PaymentStatus == paymentStatus);

        var list = await query.OrderByDescending(e => e.EnrollmentDate).Take(150).ToListAsync();
        ViewBag.StatusFilter = status;
        ViewBag.PaymentFilter = paymentStatus;
        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> VerifyPayment(int id)
    {
        var enr = await _db.Enrollments
            .Include(e => e.Student)
            .Include(e => e.Course)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (enr == null) return NotFound();

        return View(new EnrollmentPaymentViewModel
        {
            EnrollmentId = enr.Id,
            EnrollmentCode = enr.EnrollmentCode,
            StudentName = $"{enr.Student.FirstName} {enr.Student.LastName}",
            StudentIdCode = enr.Student.StudentId ?? "",
            StudentIdVerified = enr.Student.IdVerified && enr.Student.ApprovalStatus == "Approved",
            CourseLabel = $"{enr.Course.CourseCode} — {enr.Course.CourseName}",
            PaymentAmount = enr.PaymentAmount,
            ReceiptNumber = enr.PaymentReceiptNumber,
            AlsoApprove = enr.Student.IdVerified && enr.Student.ApprovalStatus == "Approved"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyPayment(EnrollmentPaymentViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var enr = await _db.Enrollments
            .Include(e => e.Student)
            .Include(e => e.Course)
            .FirstOrDefaultAsync(e => e.Id == model.EnrollmentId);
        if (enr == null) return NotFound();

        enr.PaymentStatus = "Paid";
        enr.PaymentAmount = model.PaymentAmount;
        enr.PaymentReceiptNumber = model.ReceiptNumber.Trim().ToUpperInvariant();
        enr.PaymentVerifiedAt = DateTime.UtcNow;
        enr.PaymentNotes = model.PaymentNotes.Trim();

        if (model.AlsoApprove && enr.Student.IdVerified && enr.Student.ApprovalStatus == "Approved")
            enr.Status = "Approved";

        _db.AuditLogs.Add(new AuditLog
        {
            EventType = "ACCOUNT_OFFICE_PAYMENT_VERIFIED",
            TargetType = "Enrollment",
            TargetId = enr.EnrollmentCode,
            Details = $"Receipt {enr.PaymentReceiptNumber} (${enr.PaymentAmount}) confirmed at Account Office for {enr.Student.StudentId}."
        });
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Account Office receipt {enr.PaymentReceiptNumber} confirmed.";
        return RedirectToAction(nameof(Enrollments));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveEnrollment(int id)
    {
        var (success, message) = await _workflow.AdminApproveEnrollmentAsync(id);
        TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Enrollments));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectEnrollment(int id)
    {
        var enr = await _db.Enrollments.FindAsync(id);
        if (enr != null)
        {
            enr.Status = "Rejected";
            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = "Enrollment rejected.";
        }
        return RedirectToAction(nameof(Enrollments));
    }

    // ─── PROMOTIONS / ANNOUNCEMENTS ──────────────────────────────────────────

    public IActionResult Promotions() => RedirectToAction(nameof(Announcements));

    public async Task<IActionResult> Announcements()
    {
        var vm = new AnnouncementsPageViewModel
        {
            Announcements = await _db.Announcements.OrderByDescending(a => a.CreatedAt).ToListAsync(),
            Promotions = await _db.Promotions.OrderByDescending(p => p.Id).ToListAsync()
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAnnouncement(int? id, string title, string content, DateTime? expiryDate, bool isActive = true)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(content))
        {
            TempData["ErrorMessage"] = "Title and content are required.";
            return RedirectToAction(nameof(Announcements));
        }

        if (id.HasValue && id.Value > 0)
        {
            var ann = await _db.Announcements.FindAsync(id.Value);
            if (ann != null)
            {
                ann.Title = title.Trim();
                ann.Content = content.Trim();
                ann.ExpiryDate = expiryDate;
                ann.IsActive = isActive;
            }
        }
        else
        {
            _db.Announcements.Add(new Announcement
            {
                Title = title.Trim(),
                Content = content.Trim(),
                ExpiryDate = expiryDate,
                IsActive = isActive
            });
        }

        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Announcement saved.";
        return RedirectToAction(nameof(Announcements));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleAnnouncement(int id)
    {
        var ann = await _db.Announcements.FindAsync(id);
        if (ann != null)
        {
            ann.IsActive = !ann.IsActive;
            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Announcement {(ann.IsActive ? "published" : "hidden")}.";
        }
        return RedirectToAction(nameof(Announcements));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAnnouncement(int id)
    {
        var ann = await _db.Announcements.FindAsync(id);
        if (ann != null)
        {
            _db.Announcements.Remove(ann);
            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = "Announcement deleted.";
        }
        return RedirectToAction(nameof(Announcements));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreatePromotion(string title, string? headline, string promoCode, int discountPercent, string? description, DateTime startDate, DateTime endDate)
    {
        if (string.IsNullOrWhiteSpace(title) || discountPercent < 0 || discountPercent > 90)
        {
            TempData["ErrorMessage"] = "Enter a valid campaign title and discount percentage (0-90%).";
            return RedirectToAction(nameof(Announcements));
        }

        _db.Promotions.Add(new Promotion
        {
            Title = title.Trim(),
            Headline = string.IsNullOrWhiteSpace(headline) ? $"Save {discountPercent}% on Tuition" : headline.Trim(),
            PromoCode = promoCode?.Trim().ToUpperInvariant() ?? "",
            DiscountPercent = discountPercent,
            Description = description?.Trim() ?? "",
            StartDate = startDate,
            EndDate = endDate,
            IsActive = true
        });
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Discount promotion created.";
        return RedirectToAction(nameof(Announcements));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TogglePromotion(int id)
    {
        var promo = await _db.Promotions.FindAsync(id);
        if (promo != null)
        {
            promo.IsActive = !promo.IsActive;
            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Promotion {(promo.IsActive ? "activated" : "paused")}.";
        }
        return RedirectToAction(nameof(Announcements));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePromotion(int id)
    {
        var promo = await _db.Promotions.FindAsync(id);
        if (promo != null)
        {
            _db.Promotions.Remove(promo);
            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = "Promotion deleted.";
        }
        return RedirectToAction(nameof(Announcements));
    }

    // ─── REPORTS & CSV EXPORTS ───────────────────────────────────────────────

    public async Task<IActionResult> Reports([FromQuery] ReportFilterViewModel filter)
    {
        filter.ReportType = string.IsNullOrWhiteSpace(filter.ReportType) ? "enrollments" : filter.ReportType;
        var report = await _reports.BuildReportAsync(filter);

        return View(new ReportsPageViewModel
        {
            Filter = filter,
            Report = report,
            Departments = await _db.Departments.Where(d => d.IsActive).OrderBy(d => d.DepartmentName).ToListAsync(),
            Courses = await _db.Courses.OrderBy(c => c.CourseCode).ToListAsync()
        });
    }

    [HttpGet]
    public async Task<IActionResult> ExportReportCsv([FromQuery] ReportFilterViewModel filter)
    {
        filter.ReportType = string.IsNullOrWhiteSpace(filter.ReportType) ? "enrollments" : filter.ReportType;
        var report = await _reports.BuildReportAsync(filter);
        var bytes = ReportService.ToCsvBytes(report.Columns, report.Rows);
        var safeSlug = new string(report.ReportType.Where(ch => char.IsLetterOrDigit(ch) || ch == '-').ToArray());
        return File(bytes, "text/csv; charset=utf-8", $"report-{safeSlug}-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    // ─── REGISTRATION SETTINGS ───────────────────────────────────────────────

    public async Task<IActionResult> Settings(int? editId)
    {
        var settings = await _db.RegistrationSettings.OrderByDescending(s => s.Id).ToListAsync();
        var activeEnrollments = await _db.Enrollments
            .Include(e => e.Course).ThenInclude(c => c.Department)
            .Where(e => e.Status == "Approved" || e.Status == "Pending")
            .ToListAsync();

        var form = new RegistrationSettingFormViewModel();
        if (editId.HasValue)
        {
            var editing = settings.FirstOrDefault(s => s.Id == editId.Value);
            if (editing != null)
            {
                form = new RegistrationSettingFormViewModel
                {
                    Id = editing.Id,
                    Semester = editing.Semester,
                    AcademicYear = editing.AcademicYear,
                    MaxCreditsPerStudent = editing.MaxCreditsPerStudent,
                    AddDropDeadline = editing.AddDropDeadline,
                    RegistrationOpen = editing.RegistrationOpen,
                    IsActive = editing.IsActive
                };
            }
        }

        var deptDist = activeEnrollments
            .GroupBy(e => e.Course.Department.DepartmentName)
            .Select(g => new ChartBarItem { Label = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToList();

        return View(new RegistrationSettingsPageViewModel
        {
            Settings = settings,
            TotalRegisteredStudents = activeEnrollments.Select(e => e.StudentUserId).Distinct().Count(),
            TotalRegisteredCourses = activeEnrollments.Select(e => e.CourseId).Distinct().Count(),
            TotalCreditsAssigned = activeEnrollments.Sum(e => e.Course.CreditHours),
            DepartmentDistribution = deptDist,
            Form = form
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSetting(RegistrationSettingFormViewModel form)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Please provide valid registration policy values.";
            return RedirectToAction(nameof(Settings));
        }

        if (form.IsActive)
        {
            var allActive = await _db.RegistrationSettings.Where(s => s.IsActive).ToListAsync();
            foreach (var s in allActive) s.IsActive = false;
        }

        if (form.Id.HasValue && form.Id.Value > 0)
        {
            var existing = await _db.RegistrationSettings.FindAsync(form.Id.Value);
            if (existing != null)
            {
                existing.Semester = form.Semester;
                existing.AcademicYear = form.AcademicYear.Trim();
                existing.MaxCreditsPerStudent = form.MaxCreditsPerStudent;
                existing.AddDropDeadline = form.AddDropDeadline;
                existing.RegistrationOpen = form.RegistrationOpen;
                existing.IsActive = form.IsActive;
            }
        }
        else
        {
            _db.RegistrationSettings.Add(new RegistrationSetting
            {
                Semester = form.Semester,
                AcademicYear = form.AcademicYear.Trim(),
                MaxCreditsPerStudent = form.MaxCreditsPerStudent,
                AddDropDeadline = form.AddDropDeadline,
                RegistrationOpen = form.RegistrationOpen,
                IsActive = form.IsActive
            });
        }

        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Registration policy saved.";
        return RedirectToAction(nameof(Settings));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleSetting(int id)
    {
        var setting = await _db.RegistrationSettings.FindAsync(id);
        if (setting != null)
        {
            setting.IsActive = !setting.IsActive;
            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Policy {(setting.IsActive ? "activated" : "deactivated")}.";
        }
        return RedirectToAction(nameof(Settings));
    }

    // ─── USER MANAGEMENT & AUDIT LOGS ────────────────────────────────────────

    public async Task<IActionResult> Users()
    {
        var allUsers = await _db.Users.Include(u => u.Department).OrderByDescending(u => u.CreatedAt).ToListAsync();
        var items = new List<UserAccountListItem>();
        foreach (var u in allUsers)
        {
            var roles = await _userManager.GetRolesAsync(u);
            items.Add(new UserAccountListItem
            {
                Id = u.Id,
                Email = u.Email ?? "",
                FullName = $"{u.FirstName} {u.LastName}",
                Role = roles.Contains("Admin") ? "Admin" : "Student",
                StudentId = u.StudentId,
                DepartmentName = u.Department?.DepartmentName ?? "Registrar Office",
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt
            });
        }

        return View(new UsersManagementViewModel
        {
            Users = items,
            AuditLogs = await _db.AuditLogs.OrderByDescending(a => a.CreatedAt).Take(40).ToListAsync(),
            Departments = await _db.Departments.Where(d => d.IsActive).OrderBy(d => d.DepartmentName).ToListAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateUser(CreateUserAccountViewModel newUser)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Please complete all required user account fields (password min 6 chars with uppercase, lowercase, digit).";
            return RedirectToAction(nameof(Users));
        }

        var email = newUser.Email.Trim().ToLowerInvariant();
        if (await _userManager.FindByEmailAsync(email) != null)
        {
            TempData["ErrorMessage"] = "An account with that email already exists.";
            return RedirectToAction(nameof(Users));
        }

        bool isStudent = newUser.Role == "Student";
        string? studentId = isStudent ? await _idGenerator.GenerateNextStudentIdAsync() : null;

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = newUser.FirstName.Trim(),
            LastName = newUser.LastName.Trim(),
            Phone = newUser.Phone?.Trim() ?? "",
            StudentId = studentId,
            DepartmentId = isStudent ? newUser.DepartmentId : null,
            ApprovalStatus = "Approved",
            IdVerified = true,
            RegistrationChannel = "Office",
            IsActive = true
        };

        var result = await _userManager.CreateAsync(user, newUser.Password);
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = string.Join(" ", result.Errors.Select(e => e.Description));
            return RedirectToAction(nameof(Users));
        }

        await _userManager.AddToRoleAsync(user, isStudent ? "Student" : "Admin");
        _db.AuditLogs.Add(new AuditLog
        {
            EventType = "USER_ACCOUNT_CREATED",
            TargetType = isStudent ? "Student" : "Admin",
            TargetId = studentId ?? email,
            Details = $"Admin provisioned {newUser.Role} account for {user.FirstName} {user.LastName} ({email})."
        });
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = $"{newUser.Role} account created for {user.Email}.";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUserStatus(string id)
    {
        if (id == _userManager.GetUserId(User))
        {
            TempData["ErrorMessage"] = "You cannot deactivate your own active administrator session.";
            return RedirectToAction(nameof(Users));
        }

        var user = await _db.Users.FindAsync(id);
        if (user != null)
        {
            user.IsActive = !user.IsActive;
            await _userManager.UpdateAsync(user);
            _db.AuditLogs.Add(new AuditLog
            {
                EventType = user.IsActive ? "USER_ACTIVATED" : "USER_DEACTIVATED",
                TargetType = "User",
                TargetId = user.StudentId ?? user.Email ?? user.Id,
                Details = $"Account status toggled to {(user.IsActive ? "Active" : "Inactive")} for {user.Email}."
            });
            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Account {user.Email} is now {(user.IsActive ? "Active" : "Inactive")}.";
        }
        return RedirectToAction(nameof(Users));
    }

    private async Task PopulateCourseDropdownsAsync()
    {
        ViewBag.Departments = await _db.Departments.Where(d => d.IsActive).OrderBy(d => d.DepartmentName).ToListAsync();
        ViewBag.Teachers = await _db.Teachers.Where(t => t.IsActive).OrderBy(t => t.TeacherCode).ToListAsync();
        ViewBag.Classrooms = await _db.Classrooms.Where(r => r.IsActive).OrderBy(r => r.RoomCode).ToListAsync();
    }
}

using System.Text;
using CourseRegistrationSystem.Data;
using CourseRegistrationSystem.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CourseRegistrationSystem.Services;

public class ReportService
{
    private readonly ApplicationDbContext _db;

    public ReportService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<ReportResultViewModel> BuildReportAsync(ReportFilterViewModel filter)
    {
        var reportType = string.IsNullOrWhiteSpace(filter.ReportType) ? "enrollments" : filter.ReportType.ToLowerInvariant();
        var search = filter.Search?.Trim().ToLowerInvariant();

        var result = new ReportResultViewModel
        {
            ReportType = reportType,
            GeneratedAt = DateTime.UtcNow
        };

        if (reportType == "students")
        {
            result.Title = "Student Directory Report";
            result.Columns = new() { "Student ID", "Full Name", "National ID", "Email", "Phone", "Department", "ID Check", "Approval", "Status", "Registered" };

            var query = _db.Users.Include(u => u.Department).Where(u => u.StudentId != null);
            if (filter.DepartmentId.HasValue) query = query.Where(u => u.DepartmentId == filter.DepartmentId.Value);
            if (filter.Status == "Active") query = query.Where(u => u.IsActive);
            else if (filter.Status == "Inactive") query = query.Where(u => !u.IsActive);
            else if (!string.IsNullOrEmpty(filter.Status)) query = query.Where(u => u.ApprovalStatus == filter.Status);
            if (filter.DateFrom.HasValue) query = query.Where(u => u.CreatedAt >= filter.DateFrom.Value);
            if (filter.DateTo.HasValue) query = query.Where(u => u.CreatedAt <= filter.DateTo.Value.AddDays(1));

            var students = await query.OrderBy(u => u.StudentId).ToListAsync();
            if (!string.IsNullOrEmpty(search))
            {
                students = students.Where(s =>
                    (s.StudentId ?? "").ToLowerInvariant().Contains(search) ||
                    $"{s.FirstName} {s.LastName}".ToLowerInvariant().Contains(search) ||
                    (s.Email ?? "").ToLowerInvariant().Contains(search) ||
                    s.NationalIdNumber.ToLowerInvariant().Contains(search)).ToList();
            }

            result.Rows = students.Select(s => new List<string>
            {
                s.StudentId ?? "Pending",
                $"{s.FirstName} {s.LastName}",
                s.NationalIdNumber,
                s.Email ?? "",
                s.Phone,
                s.Department?.DepartmentName ?? "Unassigned",
                s.IdVerified ? "Verified" : "Pending Check",
                s.ApprovalStatus,
                s.IsActive ? "Active" : "Inactive",
                s.CreatedAt.ToString("yyyy-MM-dd")
            }).ToList();
        }
        else if (reportType == "courses")
        {
            result.Title = "Course Catalog & Enrollment Report";
            result.Columns = new() { "Course Code", "Course Name", "Department", "Instructor", "Classroom", "Term", "Credits", "Tuition", "Enrolled", "Capacity", "Available" };

            var query = _db.Courses.Include(c => c.Department).AsQueryable();
            if (filter.DepartmentId.HasValue) query = query.Where(c => c.DepartmentId == filter.DepartmentId.Value);
            if (filter.CourseId.HasValue) query = query.Where(c => c.Id == filter.CourseId.Value);
            if (!string.IsNullOrEmpty(filter.Semester)) query = query.Where(c => c.Semester == filter.Semester);
            if (!string.IsNullOrEmpty(filter.AcademicYear)) query = query.Where(c => c.AcademicYear == filter.AcademicYear);

            var courses = await query.OrderBy(c => c.CourseCode).ToListAsync();
            var counts = await _db.Enrollments
                .Where(e => e.Status == "Approved" || e.Status == "Pending")
                .GroupBy(e => e.CourseId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);

            if (!string.IsNullOrEmpty(search))
            {
                courses = courses.Where(c =>
                    c.CourseCode.ToLowerInvariant().Contains(search) ||
                    c.CourseName.ToLowerInvariant().Contains(search) ||
                    c.InstructorName.ToLowerInvariant().Contains(search)).ToList();
            }

            result.Rows = courses.Select(c =>
            {
                var enrolled = counts.GetValueOrDefault(c.Id, 0);
                return new List<string>
                {
                    c.CourseCode,
                    c.CourseName,
                    c.Department.DepartmentName,
                    c.InstructorName,
                    c.Classroom,
                    $"{c.Semester} {c.AcademicYear}",
                    c.CreditHours.ToString(),
                    c.IsFree ? "$0 (Free)" : $"${c.TuitionFee:0.00}",
                    enrolled.ToString(),
                    c.MaximumCapacity.ToString(),
                    Math.Max(0, c.MaximumCapacity - enrolled).ToString()
                };
            }).ToList();
        }
        else if (reportType == "departments")
        {
            result.Title = "Department Academic Summary Report";
            result.Columns = new() { "Code", "Department Name", "Active Courses", "Assigned Faculty", "Total Seat Capacity", "Active Enrollments", "Available Seats" };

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

            if (filter.DepartmentId.HasValue)
                depts = depts.Where(d => d.Id == filter.DepartmentId.Value).ToList();

            if (!string.IsNullOrEmpty(search))
                depts = depts.Where(d =>
                    d.DepartmentCode.ToLowerInvariant().Contains(search) ||
                    d.DepartmentName.ToLowerInvariant().Contains(search)).ToList();

            result.Rows = depts.Select(d =>
            {
                var active = d.Courses.Where(c => c.IsActive).ToList();
                var cap = active.Sum(c => c.MaximumCapacity);
                var enr = active.Sum(c => enrollByCourse.GetValueOrDefault(c.Id, 0));
                return new List<string>
                {
                    d.DepartmentCode,
                    d.DepartmentName,
                    active.Count.ToString(),
                    d.Teachers.Count(t => t.IsActive).ToString(),
                    cap.ToString(),
                    enr.ToString(),
                    Math.Max(0, cap - enr).ToString()
                };
            }).ToList();
        }
        else if (reportType == "course-capacity")
        {
            result.Title = "Course Capacity Utilization Report";
            result.Columns = new() { "Course Code", "Course Name", "Department", "Term", "Enrolled", "Max Capacity", "Available Seats", "Utilization %" };

            var query = _db.Courses.Include(c => c.Department).Where(c => c.IsActive);
            if (filter.DepartmentId.HasValue) query = query.Where(c => c.DepartmentId == filter.DepartmentId.Value);
            if (filter.CourseId.HasValue) query = query.Where(c => c.Id == filter.CourseId.Value);
            if (!string.IsNullOrEmpty(filter.Semester)) query = query.Where(c => c.Semester == filter.Semester);
            if (!string.IsNullOrEmpty(filter.AcademicYear)) query = query.Where(c => c.AcademicYear == filter.AcademicYear);

            var courses = await query.OrderBy(c => c.CourseCode).ToListAsync();
            var counts = await _db.Enrollments
                .Where(e => e.Status == "Approved" || e.Status == "Pending")
                .GroupBy(e => e.CourseId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);

            if (!string.IsNullOrEmpty(search))
                courses = courses.Where(c => c.CourseCode.ToLowerInvariant().Contains(search) || c.CourseName.ToLowerInvariant().Contains(search)).ToList();

            result.Rows = courses.Select(c =>
            {
                var enrolled = counts.GetValueOrDefault(c.Id, 0);
                var pct = c.MaximumCapacity > 0 ? Math.Round((double)enrolled / c.MaximumCapacity * 100.0, 1) : 0;
                return new List<string>
                {
                    c.CourseCode,
                    c.CourseName,
                    c.Department.DepartmentName,
                    $"{c.Semester} {c.AcademicYear}",
                    enrolled.ToString(),
                    c.MaximumCapacity.ToString(),
                    Math.Max(0, c.MaximumCapacity - enrolled).ToString(),
                    $"{pct:0.0}%"
                };
            }).ToList();
        }
        else
        {
            bool isHistory = reportType == "student-history";
            result.Title = isHistory ? "Student Enrollment History Report" : "Course Enrollment Activity Report";
            result.Columns = new() { "Enrollment Code", "Student ID", "Student Name", "Course Code", "Course Name", "Department", "Term", "Credits", "Tuition / Receipt", "Status", "Submitted" };

            var query = _db.Enrollments
                .Include(e => e.Student)
                .Include(e => e.Course).ThenInclude(c => c.Department)
                .AsQueryable();

            if (filter.DepartmentId.HasValue) query = query.Where(e => e.Course.DepartmentId == filter.DepartmentId.Value);
            if (filter.CourseId.HasValue) query = query.Where(e => e.CourseId == filter.CourseId.Value);
            if (!string.IsNullOrEmpty(filter.Semester)) query = query.Where(e => e.Course.Semester == filter.Semester);
            if (!string.IsNullOrEmpty(filter.AcademicYear)) query = query.Where(e => e.Course.AcademicYear == filter.AcademicYear);
            if (!string.IsNullOrEmpty(filter.Status) && filter.Status is not ("Active" or "Inactive"))
                query = query.Where(e => e.Status == filter.Status);
            if (filter.DateFrom.HasValue) query = query.Where(e => e.EnrollmentDate >= filter.DateFrom.Value);
            if (filter.DateTo.HasValue) query = query.Where(e => e.EnrollmentDate <= filter.DateTo.Value.AddDays(1));

            var enrollments = await query.OrderByDescending(e => e.EnrollmentDate).Take(500).ToListAsync();
            if (!string.IsNullOrEmpty(search))
            {
                enrollments = enrollments.Where(e =>
                    e.EnrollmentCode.ToLowerInvariant().Contains(search) ||
                    (e.Student.StudentId ?? "").ToLowerInvariant().Contains(search) ||
                    $"{e.Student.FirstName} {e.Student.LastName}".ToLowerInvariant().Contains(search) ||
                    e.Course.CourseCode.ToLowerInvariant().Contains(search) ||
                    e.Course.CourseName.ToLowerInvariant().Contains(search)).ToList();
            }

            result.Rows = enrollments.Select(e => new List<string>
            {
                e.EnrollmentCode,
                e.Student.StudentId ?? "Pending",
                $"{e.Student.FirstName} {e.Student.LastName}",
                e.Course.CourseCode,
                e.Course.CourseName,
                e.Course.Department.DepartmentName,
                $"{e.Course.Semester} {e.Course.AcademicYear}",
                e.Course.CreditHours.ToString(),
                e.PaymentStatus == "Paid" ? $"Paid ${e.PaymentAmount:0.00} ({e.PaymentReceiptNumber})" : e.PaymentStatus == "Waived" ? "Waived ($0 Free)" : $"Unpaid (${e.PaymentAmount:0.00})",
                e.Status,
                e.EnrollmentDate.ToString("yyyy-MM-dd")
            }).ToList();
        }

        return result;
    }

    public static byte[] ToCsvBytes(IEnumerable<string> columns, IEnumerable<IEnumerable<string>> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", columns.Select(EscapeCsvCell)));
        foreach (var row in rows)
        {
            sb.AppendLine(string.Join(",", row.Select(EscapeCsvCell)));
        }

        // Prefix UTF-8 BOM so Microsoft Excel opens Unicode names cleanly
        var bom = new byte[] { 0xEF, 0xBB, 0xBF };
        var body = Encoding.UTF8.GetBytes(sb.ToString());
        var combined = new byte[bom.Length + body.Length];
        Buffer.BlockCopy(bom, 0, combined, 0, bom.Length);
        Buffer.BlockCopy(body, 0, combined, bom.Length, body.Length);
        return combined;
    }

    private static string EscapeCsvCell(string? value)
    {
        var text = value ?? string.Empty;
        if (text.Length > 0 && (text[0] == '=' || text[0] == '+' || text[0] == '-' || text[0] == '@' || text[0] == '\t' || text[0] == '\r'))
        {
            text = "'" + text;
        }
        return "\"" + text.Replace("\"", "\"\"") + "\"";
    }
}

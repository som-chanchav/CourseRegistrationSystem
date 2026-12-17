using CourseRegistrationSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CourseRegistrationSystem.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        // Creates database & schema on first local run (supports both migrations or EnsureCreated)
        var pendingMigrations = await db.Database.GetPendingMigrationsAsync();
        if (pendingMigrations.Any())
        {
            await db.Database.MigrateAsync();
        }
        else
        {
            await db.Database.EnsureCreatedAsync();
        }

        // Upgrade existing LocalDB databases seamlessly if new tables/columns were added
        if (db.Database.IsSqlServer())
        {
            await db.Database.ExecuteSqlRawAsync(@"
                IF OBJECT_ID(N'[dbo].[Announcements]', N'U') IS NULL
                BEGIN
                    CREATE TABLE [dbo].[Announcements] (
                        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                        [Title] NVARCHAR(160) NOT NULL,
                        [Content] NVARCHAR(2000) NOT NULL,
                        [ExpiryDate] DATETIME2 NULL,
                        [IsActive] BIT NOT NULL DEFAULT 1,
                        [CreatedAt] DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
                    );
                END
                IF COL_LENGTH(N'[dbo].[Promotions]', N'Headline') IS NULL
                BEGIN
                    ALTER TABLE [dbo].[Promotions] ADD [Headline] NVARCHAR(180) NOT NULL CONSTRAINT DF_Promotions_Headline DEFAULT N'';
                END
                IF COL_LENGTH(N'[dbo].[Promotions]', N'AppliesTo') IS NULL
                BEGIN
                    ALTER TABLE [dbo].[Promotions] ADD [AppliesTo] NVARCHAR(160) NOT NULL CONSTRAINT DF_Promotions_AppliesTo DEFAULT N'All Paid Degree & IT Programs';
                END
            ");
        }

        // 1. Seed Identity Roles
        foreach (var roleName in new[] { "Admin", "Student" })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        // 2. Seed Departments
        if (!await db.Departments.AnyAsync())
        {
            db.Departments.AddRange(
                new Department { DepartmentCode = "IT", DepartmentName = "Information Technology", Description = "Network systems, databases, cloud architecture, and software platforms." },
                new Department { DepartmentCode = "CS", DepartmentName = "Computer Science", Description = "Algorithms, programming foundations, artificial intelligence, and software engineering." },
                new Department { DepartmentCode = "CYB", DepartmentName = "Cybersecurity", Description = "Network security, ethical defense, and enterprise governance." },
                new Department { DepartmentCode = "BUS", DepartmentName = "Business & Office Skills", Description = "Management, accounting, Microsoft Office productivity, and workplace skills." },
                new Department { DepartmentCode = "ENG", DepartmentName = "English & Communication", Description = "Academic writing, workplace English, and professional presentations." },
                new Department { DepartmentCode = "DATA", DepartmentName = "Data Science & Analytics", Description = "SQL databases, spreadsheet analytics, visualization, and statistical modeling." }
            );
            await db.SaveChangesAsync();
        }

        var depts = await db.Departments.ToDictionaryAsync(d => d.DepartmentCode, d => d.Id);

        // 3. Seed Registration Setting & 20% Seasonal Promotion
        if (!await db.RegistrationSettings.AnyAsync())
        {
            db.RegistrationSettings.Add(new RegistrationSetting
            {
                Semester = "Fall",
                AcademicYear = "2026-2027",
                MaxCreditsPerStudent = 18,
                RegistrationOpen = true,
                AddDropDeadline = DateTime.UtcNow.AddMonths(2),
                IsActive = true
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Promotions.AnyAsync())
        {
            db.Promotions.Add(new Promotion
            {
                Title = "Early Bird Semester Tuition Promotion — Save 20%",
                Headline = "Get 20% OFF Tuition on Paid IT & Degree Courses",
                PromoCode = "EARLY20",
                DiscountPercent = 20,
                AppliesTo = "All Paid Degree & IT Programs",
                Description = "Register before the deadline and get 20% off all paid university courses. Free skill workshops remain $0!",
                StartDate = DateTime.UtcNow.AddDays(-7),
                EndDate = DateTime.UtcNow.AddDays(45),
                IsActive = true
            });
            await db.SaveChangesAsync();
        }
        else
        {
            var existingPromo = await db.Promotions.FirstOrDefaultAsync(p => string.IsNullOrEmpty(p.Headline));
            if (existingPromo != null)
            {
                existingPromo.Headline = $"Get {existingPromo.DiscountPercent}% OFF Tuition on Paid IT & Degree Courses";
                existingPromo.AppliesTo = "All Paid Degree & IT Programs";
                await db.SaveChangesAsync();
            }
        }

        if (!await db.Announcements.AnyAsync())
        {
            db.Announcements.AddRange(
                new Announcement
                {
                    Title = "Fall 2026–2027 Course Registration Open",
                    Content = "Online registration for IT, Cybersecurity, Business, and Free Skill courses is open. Please verify your physical National ID at the University Office to activate your student portal.",
                    ExpiryDate = DateTime.UtcNow.AddMonths(3),
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow.AddDays(-5)
                },
                new Announcement
                {
                    Title = "Account Office Tuition Payment Reminder",
                    Content = "Students enrolling in paid university courses must settle tuition at the University Account Office before the course payment deadline so Administration can finalize course approval.",
                    ExpiryDate = DateTime.UtcNow.AddMonths(2),
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow.AddDays(-2)
                },
                new Announcement
                {
                    Title = "100% Free Office & English Career Workshops",
                    Content = "Computer Skills Mastery (Word, Excel & PowerPoint) and Practical English & Academic Communication are completely tuition-free ($0) for verified students.",
                    ExpiryDate = DateTime.UtcNow.AddMonths(3),
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow.AddDays(-1)
                }
            );
            await db.SaveChangesAsync();
        }

        // 4. Seed Admin & Flagship Student Accounts
        var adminUser = await userManager.FindByEmailAsync("admin@university.edu");
        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = "admin@university.edu",
                Email = "admin@university.edu",
                EmailConfirmed = true,
                FirstName = "Registrar",
                LastName = "Administrator",
                Phone = "+1 (555) 100-0001",
                ApprovalStatus = "Approved",
                IdVerified = true,
                RegistrationChannel = "Office",
                IsActive = true
            };
            await userManager.CreateAsync(adminUser, "Admin@123");
            await userManager.AddToRoleAsync(adminUser, "Admin");
        }

        var demoStudent = await userManager.FindByEmailAsync("student@university.edu");
        if (demoStudent == null)
        {
            demoStudent = new ApplicationUser
            {
                UserName = "student@university.edu",
                Email = "student@university.edu",
                EmailConfirmed = true,
                FirstName = "Maya",
                LastName = "Chen",
                StudentId = "STU-2026-001",
                NationalIdNumber = "NID-2026-0001",
                Phone = "+1 (555) 201-1001",
                Gender = "Female",
                DateOfBirth = "2004-04-18",
                Address = "102 University Way, Academic District",
                DepartmentId = depts["IT"],
                ApprovalStatus = "Approved",
                IdVerified = true,
                RegistrationChannel = "Office",
                VerifiedAt = DateTime.UtcNow.AddDays(-5),
                VerificationNotes = "Physical ID matched at University Office.",
                IsActive = true
            };
            await userManager.CreateAsync(demoStudent, "Student@123");
            await userManager.AddToRoleAsync(demoStudent, "Student");
        }

        // Seed 35 additional students so every course starts with 30+ enrolled students
        var existingStudents = await userManager.GetUsersInRoleAsync("Student");
        if (existingStudents.Count < 35)
        {
            string[] firstNames = { "Liam", "Sofia", "Noah", "Aria", "Ethan", "Zoe", "Lucas", "Mila", "Aiden", "Chloe", "Mason", "Hannah", "Caleb", "Nadia", "Owen", "Layla", "Daniel", "Grace", "Julian", "Kira", "Henry", "Elena", "Leo", "Ruby", "Isaac", "Nora", "Nathan", "Tessa", "Ryan", "Claire", "Dylan", "Vera", "Aaron", "Ivy", "Victor" };
            string[] lastNames = { "Patel", "Alvarez", "Kim", "Brooks", "Santos", "Sokha", "Tan", "Vann", "Nguyen", "Park", "Cruz", "Dara", "Rithy", "Lin", "Wong", "Reyes", "Lee", "Okafor", "Khan", "Silva", "Mendes", "Sato", "Ibrahim", "Lim", "Cho", "Morgan", "Bennett", "Reed", "Foster", "Gomez", "Ross", "Hayes", "Price", "Perry", "Long" };
            var deptIds = depts.Values.ToArray();

            for (int i = 0; i < 35; i++)
            {
                var seq = i + 2;
                var email = $"student{seq:D3}@university.edu";
                if (await userManager.FindByEmailAsync(email) != null) continue;

                var stu = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FirstName = firstNames[i % firstNames.Length],
                    LastName = lastNames[i % lastNames.Length],
                    StudentId = $"STU-2026-{seq:D3}",
                    NationalIdNumber = $"NID-2026-{seq:D4}",
                    Phone = $"+1 (555) 201-{1000 + seq}",
                    Gender = i % 2 == 0 ? "Male" : "Female",
                    DateOfBirth = $"200{(i % 4) + 2}-0{(i % 9) + 1}-1{(i % 8) + 0}",
                    Address = $"{10 + seq} Campus View Ave",
                    DepartmentId = deptIds[i % deptIds.Length],
                    ApprovalStatus = "Approved",
                    IdVerified = true,
                    RegistrationChannel = "Office",
                    VerifiedAt = DateTime.UtcNow.AddDays(-3),
                    VerificationNotes = "Verified during initial semester intake.",
                    IsActive = true
                };
                await userManager.CreateAsync(stu, "Student@123");
                await userManager.AddToRoleAsync(stu, "Student");
            }
        }

        // 5. Seed Classrooms
        if (!await db.Classrooms.AnyAsync())
        {
            db.Classrooms.AddRange(
                new Classroom { RoomCode = "IT-LAB-101", RoomName = "IT Systems Lab 101", Building = "Innovation Hall", Floor = "1st Floor", Capacity = 50, RoomType = "Computer Lab", Equipment = "50 Workstations, Projector, Dual Fiber" },
                new Classroom { RoomCode = "ENG-204", RoomName = "Lecture Room 204", Building = "Academic Wing B", Floor = "2nd Floor", Capacity = 60, RoomType = "Lecture Hall", Equipment = "Smart Board, Audio System" },
                new Classroom { RoomCode = "CYB-LAB-302", RoomName = "Cyber Defense Lab 302", Building = "Tech Center", Floor = "3rd Floor", Capacity = 45, RoomType = "Computer Lab", Equipment = "Isolated Security Sandbox Racks" },
                new Classroom { RoomCode = "BUS-108", RoomName = "Seminar Hall 108", Building = "Commerce Building", Floor = "1st Floor", Capacity = 55, RoomType = "Seminar Room", Equipment = "Projector, Whiteboard Wall" },
                new Classroom { RoomCode = "ENG-112", RoomName = "Language Studio 112", Building = "Humanities Hall", Floor = "1st Floor", Capacity = 50, RoomType = "Workshop Room", Equipment = "Headsets, Interactive Display" },
                new Classroom { RoomCode = "SKL-105", RoomName = "Office Skills Lab 105", Building = "Student Commons", Floor = "1st Floor", Capacity = 60, RoomType = "Computer Lab", Equipment = "Microsoft 365 Student Suites" }
            );
            await db.SaveChangesAsync();
        }
        var rooms = await db.Classrooms.ToDictionaryAsync(r => r.RoomCode, r => r);

        // 6. Seed Teachers
        if (!await db.Teachers.AnyAsync())
        {
            db.Teachers.AddRange(
                new Teacher { TeacherCode = "TCH-101", FullName = "Dr. Rachel Lin", Email = "r.lin@university.edu", Phone = "+1 (555) 310-0101", DepartmentId = depts["IT"], Specialization = "IT Infrastructure & Databases", OfficeLocation = "Innovation Hall 204", Bio = "Senior lecturer in enterprise IT and relational SQL databases." },
                new Teacher { TeacherCode = "TCH-102", FullName = "Prof. David Kim", Email = "d.kim@university.edu", Phone = "+1 (555) 310-0102", DepartmentId = depts["CS"], Specialization = "ASP.NET Core, C# & Web Architecture", OfficeLocation = "Tech Center 310", Bio = "Full-stack software architect specializing in .NET and cloud APIs." },
                new Teacher { TeacherCode = "TCH-103", FullName = "Dr. Elena Morales", Email = "e.morales@university.edu", Phone = "+1 (555) 310-0103", DepartmentId = depts["CYB"], Specialization = "Network Defense & Ethical Hacking", OfficeLocation = "Tech Center 402", Bio = "Cybersecurity researcher and enterprise defense advisor." },
                new Teacher { TeacherCode = "TCH-104", FullName = "Prof. Marcus Vance", Email = "m.vance@university.edu", Phone = "+1 (555) 310-0104", DepartmentId = depts["BUS"], Specialization = "Business Management & Excel Analytics", OfficeLocation = "Commerce 115", Bio = "Management educator focused on financial modeling and office productivity." },
                new Teacher { TeacherCode = "TCH-105", FullName = "Ms. Claire Bennett", Email = "c.bennett@university.edu", Phone = "+1 (555) 310-0105", DepartmentId = depts["ENG"], Specialization = "Workplace English & Presentations", OfficeLocation = "Humanities 209", Bio = "TESOL specialist in practical business communication." },
                new Teacher { TeacherCode = "TCH-106", FullName = "Mr. Sokha Rithy", Email = "s.rithy@university.edu", Phone = "+1 (555) 310-0106", DepartmentId = depts["DATA"], Specialization = "Computer Literacy & Data Visualization", OfficeLocation = "Student Commons 108", Bio = "Certified Microsoft Office Master Instructor and SQL mentor." }
            );
            await db.SaveChangesAsync();
        }
        var teachersByCode = await db.Teachers.ToDictionaryAsync(t => t.TeacherCode, t => t);

        // 7. Seed Flagship & Free Skill Courses (with Program Subjects, Schedules, and Covers)
        if (!await db.Courses.AnyAsync())
        {
            var startWindow = DateTime.UtcNow.AddDays(-7);
            var endWindow = DateTime.UtcNow.AddMonths(3);

            var courses = new List<Course>
            {
                new()
                {
                    CourseCode = "IT-101",
                    CourseName = "Information Technology & C# Enterprise Systems",
                    ProgramTitle = "B.Sc. Information Technology Core Program",
                    Description = "Comprehensive IT program covering C# OOP, ASP.NET Core MVC architecture, SQL Server administration, and campus network infrastructure.",
                    DepartmentId = depts["IT"],
                    CreditHours = 4,
                    TeacherId = teachersByCode["TCH-101"].Id,
                    InstructorName = teachersByCode["TCH-101"].FullName,
                    ClassroomId = rooms["IT-LAB-101"].Id,
                    Classroom = rooms["IT-LAB-101"].RoomName,
                    ImageUrl = "/images/course_it_systems_1797242876645.jpg",
                    Semester = "Fall",
                    AcademicYear = "2026-2027",
                    MaximumCapacity = 48,
                    IsFree = false,
                    TuitionFee = 450m,
                    RegistrationStartDate = startWindow,
                    RegistrationEndDate = endWindow,
                    Subjects = new List<CourseSubject>
                    {
                        new() { ModuleOrder = 1, SubjectCode = "IT-M1", SubjectTitle = "C# & Object-Oriented Programming", TopicsCovered = "Classes, interfaces, LINQ, async/await patterns", HoursCount = 14 },
                        new() { ModuleOrder = 2, SubjectCode = "IT-M2", SubjectTitle = "ASP.NET Core MVC & Razor Views", TopicsCovered = "Controllers, Models, ViewModels, Bootstrap 5 UI, Validation", HoursCount = 16 },
                        new() { ModuleOrder = 3, SubjectCode = "IT-M3", SubjectTitle = "SQL Server & Entity Framework Core", TopicsCovered = "Code-First Migrations, Fluent API, Joins, Transactions", HoursCount = 14 }
                    },
                    Meetings = new List<CourseMeeting>
                    {
                        new() { DayOfWeekName = "Monday", StartTime = "08:30", EndTime = "10:30", Classroom = "IT Systems Lab 101" },
                        new() { DayOfWeekName = "Wednesday", StartTime = "08:30", EndTime = "10:30", Classroom = "IT Systems Lab 101" }
                    }
                },
                new()
                {
                    CourseCode = "FREE-COMP-01",
                    CourseName = "Computer Skills Mastery: Word, Excel & PowerPoint",
                    ProgramTitle = "Free Community Digital Literacy Program",
                    Description = "100% Free hands-on training in Microsoft Word formatting, Excel formulas & pivot tables, and executive PowerPoint presentation design.",
                    DepartmentId = depts["BUS"],
                    CreditHours = 2,
                    TeacherId = teachersByCode["TCH-106"].Id,
                    InstructorName = teachersByCode["TCH-106"].FullName,
                    ClassroomId = rooms["SKL-105"].Id,
                    Classroom = rooms["SKL-105"].RoomName,
                    ImageUrl = "/images/course_office_skills_1797242877517.jpg",
                    Semester = "Fall",
                    AcademicYear = "2026-2027",
                    MaximumCapacity = 60,
                    IsFree = true,
                    TuitionFee = 0m,
                    RegistrationStartDate = startWindow,
                    RegistrationEndDate = endWindow,
                    Subjects = new List<CourseSubject>
                    {
                        new() { ModuleOrder = 1, SubjectCode = "OFF-1", SubjectTitle = "Microsoft Word Professional Documents", TopicsCovered = "Styles, mail merge, academic reports, tables of contents", HoursCount = 8 },
                        new() { ModuleOrder = 2, SubjectCode = "OFF-2", SubjectTitle = "Microsoft Excel Spreadsheets & Formulas", TopicsCovered = "VLOOKUP/XLOOKUP, SUMIFS, charts, pivot tables", HoursCount = 10 },
                        new() { ModuleOrder = 3, SubjectCode = "OFF-3", SubjectTitle = "Microsoft PowerPoint Visual Decks", TopicsCovered = "Master slides, animations, infographic design", HoursCount = 6 }
                    },
                    Meetings = new List<CourseMeeting>
                    {
                        new() { DayOfWeekName = "Saturday", StartTime = "09:00", EndTime = "12:00", Classroom = "Office Skills Lab 105" },
                        new() { DayOfWeekName = "Sunday", StartTime = "09:00", EndTime = "12:00", Classroom = "Office Skills Lab 105" }
                    }
                },
                new()
                {
                    CourseCode = "FREE-ENG-01",
                    CourseName = "Practical English & Academic Communication",
                    ProgramTitle = "Free Foundation English Program",
                    Description = "Free foundation course developing confident speaking, workplace email writing, academic vocabulary, and public presentation fluency.",
                    DepartmentId = depts["ENG"],
                    CreditHours = 2,
                    TeacherId = teachersByCode["TCH-105"].Id,
                    InstructorName = teachersByCode["TCH-105"].FullName,
                    ClassroomId = rooms["ENG-112"].Id,
                    Classroom = rooms["ENG-112"].RoomName,
                    ImageUrl = "/images/course_english_comm_1797242877651.jpg",
                    Semester = "Fall",
                    AcademicYear = "2026-2027",
                    MaximumCapacity = 50,
                    IsFree = true,
                    TuitionFee = 0m,
                    RegistrationStartDate = startWindow,
                    RegistrationEndDate = endWindow,
                    Subjects = new List<CourseSubject>
                    {
                        new() { ModuleOrder = 1, SubjectCode = "ENG-1", SubjectTitle = "Workplace Grammar & Business Writing", TopicsCovered = "Emails, resumes, concise reporting", HoursCount = 10 },
                        new() { ModuleOrder = 2, SubjectCode = "ENG-2", SubjectTitle = "Speaking & Interview Confidence", TopicsCovered = "Pronunciation, Q&A practice, group briefings", HoursCount = 12 }
                    },
                    Meetings = new List<CourseMeeting>
                    {
                        new() { DayOfWeekName = "Tuesday", StartTime = "18:00", EndTime = "20:00", Classroom = "Language Studio 112" },
                        new() { DayOfWeekName = "Thursday", StartTime = "18:00", EndTime = "20:00", Classroom = "Language Studio 112" }
                    }
                },
                new()
                {
                    CourseCode = "CS-202",
                    CourseName = "Full-Stack Web Engineering with ASP.NET Core",
                    ProgramTitle = "Software Engineering Specialization",
                    Description = "Design production MVC web applications with Identity authentication, Role-based Authorization, Razor components, and SQL Server repositories.",
                    DepartmentId = depts["CS"],
                    CreditHours = 3,
                    TeacherId = teachersByCode["TCH-102"].Id,
                    InstructorName = teachersByCode["TCH-102"].FullName,
                    ClassroomId = rooms["ENG-204"].Id,
                    Classroom = rooms["ENG-204"].RoomName,
                    ImageUrl = "/images/course_web_cloud_1797242877076.jpg",
                    Semester = "Fall",
                    AcademicYear = "2026-2027",
                    MaximumCapacity = 50,
                    IsFree = false,
                    TuitionFee = 520m,
                    RegistrationStartDate = startWindow,
                    RegistrationEndDate = endWindow,
                    Subjects = new List<CourseSubject>
                    {
                        new() { ModuleOrder = 1, SubjectCode = "WEB-1", SubjectTitle = "ASP.NET Core Identity & Security", TopicsCovered = "Cookie auth, RBAC, AntiForgery, Password hashing", HoursCount = 12 },
                        new() { ModuleOrder = 2, SubjectCode = "WEB-2", SubjectTitle = "Bootstrap 5 Responsive UI & CRUD", TopicsCovered = "Tag helpers, DataAnnotations validation, modals", HoursCount = 14 }
                    },
                    Meetings = new List<CourseMeeting>
                    {
                        new() { DayOfWeekName = "Tuesday", StartTime = "13:30", EndTime = "15:30", Classroom = "Lecture Room 204" },
                        new() { DayOfWeekName = "Thursday", StartTime = "13:30", EndTime = "15:30", Classroom = "Lecture Room 204" }
                    }
                },
                new()
                {
                    CourseCode = "CYB-301",
                    CourseName = "Cybersecurity & Network Defense",
                    ProgramTitle = "B.Sc. Cybersecurity Track",
                    Description = "Hands-on packet inspection, firewall hardening, OWASP Top 10 defense, and incident response drills in our isolated cyber range.",
                    DepartmentId = depts["CYB"],
                    CreditHours = 3,
                    TeacherId = teachersByCode["TCH-103"].Id,
                    InstructorName = teachersByCode["TCH-103"].FullName,
                    ClassroomId = rooms["CYB-LAB-302"].Id,
                    Classroom = rooms["CYB-LAB-302"].RoomName,
                    ImageUrl = "/images/course_engineering_ece_1797242878775.jpg",
                    Semester = "Fall",
                    AcademicYear = "2026-2027",
                    MaximumCapacity = 45,
                    IsFree = false,
                    TuitionFee = 480m,
                    RegistrationStartDate = startWindow,
                    RegistrationEndDate = endWindow,
                    Subjects = new List<CourseSubject>
                    {
                        new() { ModuleOrder = 1, SubjectCode = "CYB-1", SubjectTitle = "Network Hardening & Zero Trust", TopicsCovered = "TLS, VPN, VLAN segmentation, intrusion alerts", HoursCount = 14 },
                        new() { ModuleOrder = 2, SubjectCode = "CYB-2", SubjectTitle = "Application Security Auditing", TopicsCovered = "SQLi prevention, XSS protection, CSRF tokens", HoursCount = 14 }
                    },
                    Meetings = new List<CourseMeeting>
                    {
                        new() { DayOfWeekName = "Monday", StartTime = "18:00", EndTime = "20:00", Classroom = "Cyber Defense Lab 302" },
                        new() { DayOfWeekName = "Friday", StartTime = "18:00", EndTime = "20:00", Classroom = "Cyber Defense Lab 302" }
                    }
                },
                new()
                {
                    CourseCode = "BUS-210",
                    CourseName = "Business Analytics & Financial Accounting",
                    ProgramTitle = "BBA Quantitative Business Core",
                    Description = "Applied corporate accounting, financial statements, KPI dashboards, and business intelligence for emerging managers.",
                    DepartmentId = depts["BUS"],
                    CreditHours = 3,
                    TeacherId = teachersByCode["TCH-104"].Id,
                    InstructorName = teachersByCode["TCH-104"].FullName,
                    ClassroomId = rooms["BUS-108"].Id,
                    Classroom = rooms["BUS-108"].RoomName,
                    ImageUrl = "/images/course_business_math_1797242878678.jpg",
                    Semester = "Fall",
                    AcademicYear = "2026-2027",
                    MaximumCapacity = 50,
                    IsFree = false,
                    TuitionFee = 400m,
                    RegistrationStartDate = startWindow,
                    RegistrationEndDate = endWindow,
                    Subjects = new List<CourseSubject>
                    {
                        new() { ModuleOrder = 1, SubjectCode = "ACC-1", SubjectTitle = "Financial Reporting & Cost Analysis", TopicsCovered = "Balance sheets, P&L statements, cash flow forecasting", HoursCount = 14 },
                        new() { ModuleOrder = 2, SubjectCode = "ACC-2", SubjectTitle = "Data-Driven Decision Modeling", TopicsCovered = "Regression, variance analysis, budget dashboards", HoursCount = 12 }
                    },
                    Meetings = new List<CourseMeeting>
                    {
                        new() { DayOfWeekName = "Saturday", StartTime = "13:30", EndTime = "16:30", Classroom = "Seminar Hall 108" }
                    }
                }
            };

            db.Courses.AddRange(courses);
            await db.SaveChangesAsync();
        }

        // 8. Ensure at least 30 students are enrolled per course
        if (!await db.Enrollments.AnyAsync())
        {
            var allCourses = await db.Courses.ToListAsync();
            var allStudents = (await userManager.GetUsersInRoleAsync("Student"))
                .Where(s => s.Email != "student@university.edu")
                .Take(32)
                .ToList();

            int codeSeq = 1001;
            var newEnrollments = new List<Enrollment>();
            foreach (var course in allCourses)
            {
                var enrolledForCourse = allStudents.Take(30).ToList();
                foreach (var stu in enrolledForCourse)
                {
                    var isWaived = course.IsFree || course.TuitionFee == 0;
                    newEnrollments.Add(new Enrollment
                    {
                        EnrollmentCode = $"ENR-2026-{codeSeq++}",
                        StudentUserId = stu.Id,
                        CourseId = course.Id,
                        Status = "Approved",
                        PaymentStatus = isWaived ? "Waived" : "Paid",
                        PaymentAmount = isWaived ? 0m : Math.Round(course.TuitionFee * 0.8m, 0),
                        PaymentDeadline = course.RegistrationEndDate,
                        PaymentReceiptNumber = isWaived ? string.Empty : $"ACC-2026-{codeSeq}",
                        PaymentVerifiedAt = isWaived ? null : DateTime.UtcNow.AddDays(-2),
                        PaymentNotes = isWaived ? "Free skill workshop — fee waived." : "Paid at University Account Office.",
                        EnrollmentDate = DateTime.UtcNow.AddDays(-4)
                    });
                }
            }

            // Also enroll demo student in 1 paid approved course and 1 free approved course
            if (demoStudent != null && allCourses.Count >= 2)
            {
                var paidCourse = allCourses.First(c => !c.IsFree);
                var freeCourse = allCourses.First(c => c.IsFree);
                newEnrollments.Add(new Enrollment
                {
                    EnrollmentCode = $"ENR-2026-{codeSeq++}",
                    StudentUserId = demoStudent.Id,
                    CourseId = paidCourse.Id,
                    Status = "Pending",
                    PaymentStatus = "Unpaid",
                    PaymentAmount = Math.Round(paidCourse.TuitionFee * 0.8m, 0),
                    PaymentDeadline = paidCourse.RegistrationEndDate,
                    Notes = "Awaiting Account Office tuition payment before Admin approval."
                });
                newEnrollments.Add(new Enrollment
                {
                    EnrollmentCode = $"ENR-2026-{codeSeq++}",
                    StudentUserId = demoStudent.Id,
                    CourseId = freeCourse.Id,
                    Status = "Approved",
                    PaymentStatus = "Waived",
                    PaymentAmount = 0m,
                    PaymentDeadline = freeCourse.RegistrationEndDate,
                    Notes = "Free skills enrollment approved."
                });
            }

            db.Enrollments.AddRange(newEnrollments);
            await db.SaveChangesAsync();
        }
    }
}

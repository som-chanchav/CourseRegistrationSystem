using CourseRegistrationSystem.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CourseRegistrationSystem.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    private readonly bool _isSqlServer;

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
        _isSqlServer = options.Extensions.Any(e =>
            e.Info.IsDatabaseProvider &&
            e.GetType().Name.Contains("SqlServer", StringComparison.OrdinalIgnoreCase));
    }

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<Classroom> Classrooms => Set<Classroom>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CourseSubject> CourseSubjects => Set<CourseSubject>();
    public DbSet<CourseMeeting> CourseMeetings => Set<CourseMeeting>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<Promotion> Promotions => Set<Promotion>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<RegistrationSetting> RegistrationSettings => Set<RegistrationSetting>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Department>()
            .HasIndex(d => d.DepartmentCode)
            .IsUnique();

        var studentIdIndex = builder.Entity<ApplicationUser>()
            .HasIndex(u => u.StudentId)
            .IsUnique();

        if (_isSqlServer)
        {
            studentIdIndex.HasFilter("[StudentId] IS NOT NULL");
        }

        builder.Entity<ApplicationUser>()
            .HasOne(u => u.Department)
            .WithMany(d => d.Students)
            .HasForeignKey(u => u.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Teacher>()
            .HasIndex(t => t.TeacherCode)
            .IsUnique();

        builder.Entity<Teacher>()
            .HasIndex(t => t.Email)
            .IsUnique();

        builder.Entity<Teacher>()
            .HasOne(t => t.Department)
            .WithMany(d => d.Teachers)
            .HasForeignKey(t => t.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Classroom>()
            .HasIndex(r => r.RoomCode)
            .IsUnique();

        builder.Entity<Course>()
            .HasIndex(c => c.CourseCode)
            .IsUnique();

        builder.Entity<Course>()
            .HasOne(c => c.Department)
            .WithMany(d => d.Courses)
            .HasForeignKey(c => c.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Course>()
            .HasOne(c => c.Teacher)
            .WithMany(t => t.Courses)
            .HasForeignKey(c => c.TeacherId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Course>()
            .HasOne(c => c.ClassroomEntity)
            .WithMany(r => r.Courses)
            .HasForeignKey(c => c.ClassroomId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<CourseSubject>()
            .HasOne(s => s.Course)
            .WithMany(c => c.Subjects)
            .HasForeignKey(s => s.CourseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<CourseMeeting>()
            .HasOne(m => m.Course)
            .WithMany(c => c.Meetings)
            .HasForeignKey(m => m.CourseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Enrollment>()
            .HasIndex(e => e.EnrollmentCode)
            .IsUnique();

        builder.Entity<Enrollment>()
            .HasOne(e => e.Student)
            .WithMany(u => u.Enrollments)
            .HasForeignKey(e => e.StudentUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Enrollment>()
            .HasOne(e => e.Course)
            .WithMany(c => c.Enrollments)
            .HasForeignKey(e => e.CourseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

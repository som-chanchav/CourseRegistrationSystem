using System.Text.RegularExpressions;
using CourseRegistrationSystem.Data;
using Microsoft.EntityFrameworkCore;

namespace CourseRegistrationSystem.Services;

public class IdGeneratorService
{
    private readonly ApplicationDbContext _db;

    public IdGeneratorService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<string> GenerateNextStudentIdAsync()
    {
        var year = DateTime.UtcNow.Year;
        var prefix = $"STU-{year}-";
        var ids = await _db.Users
            .Where(u => u.StudentId != null)
            .Select(u => u.StudentId!)
            .ToListAsync();

        var pattern = new Regex($@"^STU-{year}-(\d+)$");
        int maxSeq = 0;
        foreach (var id in ids)
        {
            var match = pattern.Match(id);
            if (match.Success && int.TryParse(match.Groups[1].Value, out var seq) && seq > maxSeq)
            {
                maxSeq = seq;
            }
        }

        for (int attempt = 1; attempt <= 50; attempt++)
        {
            var candidate = $"{prefix}{(maxSeq + attempt):D3}";
            if (!await _db.Users.AnyAsync(u => u.StudentId == candidate))
            {
                return candidate;
            }
        }

        return $"{prefix}{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() % 1000000:D6}";
    }

    public async Task<string> GenerateNextTeacherCodeAsync()
    {
        var codes = await _db.Teachers.Select(t => t.TeacherCode).ToListAsync();
        var pattern = new Regex(@"^TCH-(\d+)$");
        int maxSeq = 100;
        foreach (var code in codes)
        {
            var match = pattern.Match(code);
            if (match.Success && int.TryParse(match.Groups[1].Value, out var seq) && seq > maxSeq)
            {
                maxSeq = seq;
            }
        }

        for (int attempt = 1; attempt <= 50; attempt++)
        {
            var candidate = $"TCH-{(maxSeq + attempt):D3}";
            if (!await _db.Teachers.AnyAsync(t => t.TeacherCode == candidate))
            {
                return candidate;
            }
        }

        return $"TCH-{DateTimeOffset.UtcNow.ToUnixTimeSeconds() % 100000:D5}";
    }
}

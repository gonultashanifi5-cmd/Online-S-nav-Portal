using Microsoft.EntityFrameworkCore;
using OnlineSinavPortali.Models;
using OnlineSinavPortali.ViewModels;

namespace OnlineSinavPortali.Repositories;

public sealed class ExamActivityRepository(AppDbContext context)
{
    public async Task<ExamActivitySnapshot> GetSnapshotAsync()
    {
        var attempts = context.ExamAttempts.AsNoTracking();
        var finished = attempts.Where(attempt => attempt.SubmittedAtUtc != null);
        var inProgress = await attempts.CountAsync(attempt => attempt.SubmittedAtUtc == null &&
            (attempt.DeadlineUtc == null || attempt.DeadlineUtc > DateTimeOffset.UtcNow));
        var completed = await finished.CountAsync();
        var latest = await finished
            .Join(context.Users.AsNoTracking(), attempt => attempt.StudentId, student => student.Id,
                (attempt, student) => new { Attempt = attempt, Student = student })
            .OrderByDescending(row => row.Attempt.SubmittedAtUtc).ThenByDescending(row => row.Attempt.Id).Take(5)
            .Select(row => new ExamSubmissionRow(row.Student.FullName ?? row.Student.UserName, row.Attempt.ExamTitle,
                row.Attempt.EarnedPoints, row.Attempt.TotalPoints, row.Attempt.SubmittedAtUtc!.Value,
                row.Attempt.DeadlineUtc != null && row.Attempt.SubmittedAtUtc == row.Attempt.DeadlineUtc))
            .ToListAsync();
        return new ExamActivitySnapshot(inProgress, completed, latest);
    }
}

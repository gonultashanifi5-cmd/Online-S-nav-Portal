using System.Linq.Expressions;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OnlineSinavPortali.Models;
using OnlineSinavPortali.Services;
using OnlineSinavPortali.ViewModels;

namespace OnlineSinavPortali.Repositories;

public sealed class StudentExamRepository(AppDbContext context, ExamActivityPublisher activity)
{
    private static readonly Expression<Func<ExamAttempt, ExamAttemptSummary>> Summary = attempt => new ExamAttemptSummary(
        attempt.Id, attempt.ExamTitle, attempt.CourseName, attempt.DeadlineUtc, attempt.SubmittedAtUtc, attempt.TotalPoints,
        attempt.EarnedPoints, attempt.CorrectCount, attempt.WrongCount, attempt.BlankCount);

    private static readonly Expression<Func<Exam, AvailableExam>> CatalogEntry = exam =>
        new AvailableExam(exam.Id, exam.CourseId, exam.Title, exam.Course.Name, exam.Questions.Count, exam.DurationMinutes);

    public async Task<StudentDashboardViewModel> GetDashboardAsync(int studentId)
    {
        await FinalizeExpiredAsync(studentId);
        var attempts = Attempts(studentId);
        var availableExams = await AccessibleExams(studentId)
            .Where(exam => exam.Questions.Any() && !attempts.Any(attempt => attempt.ExamId == exam.Id))
            .OrderBy(exam => exam.Course.Name).ThenBy(exam => exam.Title)
            .Select(CatalogEntry)
            .ToListAsync();

        var history = await attempts.OrderByDescending(attempt => attempt.Id).Select(Summary).ToListAsync();
        return new StudentDashboardViewModel(availableExams, history);
    }

    public Task<AvailableExam?> GetAvailableExamAsync(int studentId, int examId) =>
        AccessibleExams(studentId).Where(exam => exam.Id == examId && exam.Questions.Any()).Select(CatalogEntry).SingleOrDefaultAsync();

    public async Task<IReadOnlyList<ExamAttemptSummary>> GetCompletedAttemptsAsync(int studentId)
    {
        await FinalizeExpiredAsync(studentId);
        return await Attempts(studentId).Where(attempt => attempt.SubmittedAtUtc != null)
            .OrderByDescending(attempt => attempt.SubmittedAtUtc).ThenByDescending(attempt => attempt.Id)
            .Select(Summary).ToListAsync();
    }

    public async Task<ExamAttemptSummary?> GetAttemptAsync(int studentId, int id)
    {
        await FinalizeExpiredAsync(studentId, id);
        return await Attempts(studentId).Where(attempt => attempt.Id == id).Select(Summary).SingleOrDefaultAsync();
    }

    public async Task<DateTimeOffset?> EnsureDeadlineAsync(int studentId, int id)
    {
        var attempt = Attempts(studentId).Where(item => item.Id == id && item.SubmittedAtUtc == null);
        var deadline = await attempt.Select(item => item.DeadlineUtc).SingleOrDefaultAsync();
        if (deadline.HasValue)
        {
            return deadline;
        }

        // Upgrade an unfinished attempt created before deadlines were recorded.
        var duration = await attempt.Select(item => context.Exams
            .Where(exam => exam.Id == item.ExamId).Select(exam => (int?)exam.DurationMinutes).FirstOrDefault())
            .SingleOrDefaultAsync();
        var newDeadline = DateTimeOffset.UtcNow.AddMinutes(duration ?? 40);
        await attempt.Where(item => item.DeadlineUtc == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.DeadlineUtc, newDeadline));
        return await attempt.Select(item => item.DeadlineUtc).SingleOrDefaultAsync();
    }

    public async Task<int?> StartAsync(int studentId, int examId)
    {
        if (await FindAttemptIdAsync(studentId, examId) is int existingId)
        {
            return existingId;
        }

        var exam = await AccessibleExams(studentId)
            .Include(exam => exam.Course)
            .Include(exam => exam.Questions).ThenInclude(question => question.Options)
            .Include(exam => exam.Questions).ThenInclude(question => question.Photo)
            .SingleOrDefaultAsync(exam => exam.Id == examId);
        if (exam is null || exam.Questions.Count == 0 || exam.Questions.Any(question => question.Options.Count != 4))
        {
            return null;
        }

        // Freeze the questions and scoring rules that this student sees.
        var attempt = new ExamAttempt
        {
            StudentId = studentId,
            ExamId = exam.Id,
            ExamTitle = exam.Title,
            CourseName = exam.Course.Name,
            DeadlineUtc = DateTimeOffset.UtcNow.AddMinutes(exam.DurationMinutes),
            TotalPoints = exam.Questions.Sum(question => question.Points),
            Questions = exam.Questions.OrderBy(question => question.Id).Select((question, index) => new ExamAttemptQuestion
            {
                Position = index + 1,
                Text = question.Text,
                Points = question.Points,
                CorrectOptionPosition = question.CorrectOptionPosition,
                OptionsJson = JsonSerializer.Serialize(question.Options.OrderBy(option => option.Position).Select(option => option.Text)),
                PhotoContentType = question.Photo?.ContentType,
                PhotoData = question.Photo?.Data
            }).ToList()
        };

        context.ExamAttempts.Add(attempt);
        try
        {
            await context.SaveChangesAsync();
            await activity.NotifyAsync();
            return attempt.Id;
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 or 547 })
        {
            return await FindAttemptIdAsync(studentId, examId);
        }
    }

    public async Task<IReadOnlyList<StudentQuestion>> GetQuestionsAsync(int studentId, int id)
    {
        var questions = await Questions(studentId, id).OrderBy(question => question.Position)
            .Select(question => new { question.Id, question.Text, question.Points, question.OptionsJson, HasPhoto = question.PhotoContentType != null })
            .ToListAsync();

        var stored = await Attempts(studentId).Where(attempt => attempt.Id == id)
            .Select(attempt => attempt.DraftAnswersJson).SingleAsync();
        var saved = ReadDraft(stored);
        return questions.Select(question => new StudentQuestion(question.Id, question.Text, question.Points,
            JsonSerializer.Deserialize<string[]>(question.OptionsJson)!, question.HasPhoto,
            saved.TryGetValue(question.Id, out var option) ? option : null)).ToList();
    }

    public Task<StudentQuestionPhoto?> GetPhotoAsync(int studentId, int id, int questionId) =>
        Questions(studentId, id)
            .Where(question => question.Id == questionId && question.PhotoContentType != null && question.PhotoData != null)
            .Select(question => new StudentQuestionPhoto(question.PhotoContentType!, question.PhotoData!))
            .SingleOrDefaultAsync();

    public async Task<bool> SaveAnswerAsync(int studentId, int id, int questionId, int option)
    {
        if (option is < 0 or > 4 || !await Questions(studentId, id).AnyAsync(question => question.Id == questionId))
        {
            return false;
        }

        var open = OpenBeforeDeadline(studentId, id);
        for (var retry = 0; retry < 4; retry++)
        {
            var previous = await open.Select(attempt => attempt.DraftAnswersJson).SingleOrDefaultAsync();
            if (previous is null)
            {
                return false;
            }

            var next = ReadDraft(previous);
            next[questionId] = option;
            var draft = JsonSerializer.Serialize(next);
            if (await open.Where(attempt => attempt.DraftAnswersJson == previous)
                .ExecuteUpdateAsync(setters => setters.SetProperty(attempt => attempt.DraftAnswersJson, draft)) > 0)
            {
                return true;
            }
        }

        return false;
    }

    public async Task<bool> SubmitAsync(int studentId, int id, IReadOnlyDictionary<int, int> answers)
    {
        var questions = await GetScoringQuestionsAsync(studentId, id);
        if (answers.Any(answer => !questions.ContainsKey(answer.Key) || answer.Value is < 0 or > 4))
        {
            return false;
        }

        var submittedAt = DateTimeOffset.UtcNow;
        if (await CompleteAsync(OpenBeforeDeadline(studentId, id), submittedAt, questions, answers) > 0)
        {
            await activity.NotifyAsync();
        }
        else
        {
            await FinalizeExpiredAsync(studentId, id);
        }

        return true;
    }

    public async Task FinalizeExpiredAsync(int? studentId = null, int? id = null, CancellationToken cancellationToken = default)
    {
        var expired = context.ExamAttempts.AsNoTracking()
            .Where(attempt => attempt.SubmittedAtUtc == null && attempt.DeadlineUtc <= DateTimeOffset.UtcNow);
        if (studentId.HasValue)
        {
            expired = expired.Where(attempt => attempt.StudentId == studentId.Value);
        }
        if (id.HasValue)
        {
            expired = expired.Where(attempt => attempt.Id == id.Value);
        }

        var due = await expired.OrderBy(attempt => attempt.DeadlineUtc).Take(50)
            .Select(attempt => new { attempt.Id, attempt.StudentId, attempt.DeadlineUtc, attempt.DraftAnswersJson })
            .ToListAsync(cancellationToken);
        var completed = 0;
        foreach (var attempt in due)
        {
            var questions = await GetScoringQuestionsAsync(attempt.StudentId, attempt.Id, cancellationToken);
            completed += await CompleteAsync(expired.Where(item => item.Id == attempt.Id && item.DraftAnswersJson == attempt.DraftAnswersJson),
                attempt.DeadlineUtc!.Value, questions, ReadDraft(attempt.DraftAnswersJson), cancellationToken);
        }

        if (completed > 0)
        {
            await activity.NotifyAsync();
        }
    }

    private IQueryable<ExamAttempt> OpenBeforeDeadline(int studentId, int id) =>
        Attempts(studentId).Where(attempt => attempt.Id == id && attempt.SubmittedAtUtc == null &&
            attempt.DeadlineUtc > DateTimeOffset.UtcNow);

    private Task<Dictionary<int, ScoringQuestion>> GetScoringQuestionsAsync(
        int studentId, int id, CancellationToken cancellationToken = default) =>
        Questions(studentId, id).Select(question => new ScoringQuestion(question.Id, question.Points, question.CorrectOptionPosition))
            .ToDictionaryAsync(question => question.Id, cancellationToken);

    private static Task<int> CompleteAsync(IQueryable<ExamAttempt> attempts, DateTimeOffset submittedAt,
        IReadOnlyDictionary<int, ScoringQuestion> questions, IReadOnlyDictionary<int, int> answers,
        CancellationToken cancellationToken = default)
    {
        var answered = questions.Values.Where(question => answers.GetValueOrDefault(question.Id) != 0).ToList();
        var correct = answered.Where(question => answers[question.Id] == question.CorrectOptionPosition).ToList();
        var earnedPoints = correct.Sum(question => question.Points);
        var correctCount = correct.Count;
        var wrongCount = answered.Count - correctCount;
        var blankCount = questions.Count - answered.Count;
        var draft = JsonSerializer.Serialize(answers);

        return attempts.ExecuteUpdateAsync(setters => setters
            .SetProperty(attempt => attempt.SubmittedAtUtc, submittedAt)
            .SetProperty(attempt => attempt.DraftAnswersJson, draft)
            .SetProperty(attempt => attempt.EarnedPoints, earnedPoints)
            .SetProperty(attempt => attempt.CorrectCount, correctCount)
            .SetProperty(attempt => attempt.WrongCount, wrongCount)
            .SetProperty(attempt => attempt.BlankCount, blankCount), cancellationToken);
    }

    private static Dictionary<int, int> ReadDraft(string json) => JsonSerializer.Deserialize<Dictionary<int, int>>(json) ?? [];

    private sealed record ScoringQuestion(int Id, int Points, int CorrectOptionPosition);

    public async Task<ExamAssignmentViewModel?> GetAssignmentsAsync(int examId)
    {
        var exam = await context.Exams.AsNoTracking().Where(item => item.Id == examId)
            .Select(item => new { item.Title, HasQuestions = item.Questions.Any() }).SingleOrDefaultAsync();
        if (exam is null)
        {
            return null;
        }

        var assigned = context.ExamAssignments.Where(item => item.ExamId == examId);
        var users = context.Users.AsNoTracking().OrderBy(user => user.FullName).ThenBy(user => user.UserName);
        var assignedStudents = await users.Where(user => assigned.Any(item => item.StudentId == user.Id))
            .Select(user => new AssignmentStudent(user.Id, user.UserName, user.FullName)).ToListAsync();
        var availableStudents = await users
            .Where(user => user.IsActive && user.Role == User.StudentRole &&
                !assigned.Any(item => item.StudentId == user.Id) &&
                !context.ExamAttempts.Any(attempt => attempt.ExamId == examId && attempt.StudentId == user.Id))
            .Select(user => new AssignmentStudent(user.Id, user.UserName, user.FullName)).ToListAsync();

        return new ExamAssignmentViewModel(examId, exam.Title, exam.HasQuestions, availableStudents, assignedStudents);
    }

    public async Task<bool> AssignAsync(int examId, int studentId)
    {
        var assignment = context.ExamAssignments.Where(item => item.ExamId == examId && item.StudentId == studentId);
        if (await assignment.AnyAsync())
        {
            return true;
        }

        if (!await context.Users.AnyAsync(user => user.Id == studentId && user.Role == User.StudentRole && user.IsActive) ||
            !await context.Questions.AnyAsync(question => question.ExamId == examId) ||
            await Attempts(studentId).AnyAsync(attempt => attempt.ExamId == examId))
        {
            return false;
        }

        context.ExamAssignments.Add(new ExamAssignment { ExamId = examId, StudentId = studentId });
        try
        {
            await context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 or 547 })
        {
            return await assignment.AnyAsync();
        }
    }

    public Task<int> RemoveAssignmentAsync(int examId, int studentId) =>
        context.ExamAssignments.Where(item => item.ExamId == examId && item.StudentId == studentId).ExecuteDeleteAsync();

    private IQueryable<Exam> AccessibleExams(int studentId) =>
        context.Exams.AsNoTracking().Where(exam => exam.IsPublished ||
            context.ExamAssignments.Any(assignment => assignment.ExamId == exam.Id && assignment.StudentId == studentId));

    private IQueryable<ExamAttempt> Attempts(int studentId) =>
        context.ExamAttempts.AsNoTracking().Where(attempt => attempt.StudentId == studentId);

    public Task<int?> FindAttemptIdAsync(int studentId, int examId) =>
        Attempts(studentId).Where(attempt => attempt.ExamId == examId).Select(attempt => (int?)attempt.Id).SingleOrDefaultAsync();

    private IQueryable<ExamAttemptQuestion> Questions(int studentId, int id) =>
        Attempts(studentId).Where(attempt => attempt.Id == id).SelectMany(attempt => attempt.Questions);
}

public sealed record StudentQuestionPhoto(string ContentType, byte[] Data);

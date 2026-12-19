namespace OnlineSinavPortali.ViewModels;

public sealed record AvailableExam(int Id, int CourseId, string Title, string CourseName, int QuestionCount, int DurationMinutes);

public sealed record StudentDashboardViewModel(
    IReadOnlyList<AvailableExam> AvailableExams, IReadOnlyList<ExamAttemptSummary> Attempts, int? SelectedCourseId = null);

public sealed record ExamAttemptSummary(
    int Id, string Title, string CourseName, DateTimeOffset? DeadlineUtc, DateTimeOffset? SubmittedAtUtc,
    int TotalPoints, int EarnedPoints, int CorrectCount, int WrongCount, int BlankCount)
{
    public bool WasAutoSubmitted => DeadlineUtc.HasValue && SubmittedAtUtc == DeadlineUtc;

    public decimal SuccessRate => TotalPoints == 0
        ? 0
        : Math.Round(EarnedPoints * 100m / TotalPoints, 1, MidpointRounding.AwayFromZero);
}

public sealed record StudentExamViewModel(
    int Id, string Title, string CourseName, DateTimeOffset DeadlineUtc, IReadOnlyList<StudentQuestion> Questions);

public sealed record StudentQuestion(int Id, string Text, int Points, string[] Options, bool HasPhoto, int? SelectedOption);

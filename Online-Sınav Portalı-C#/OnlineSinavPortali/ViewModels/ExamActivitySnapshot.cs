namespace OnlineSinavPortali.ViewModels;

public sealed record ExamActivitySnapshot(int InProgress, int Completed, IReadOnlyList<ExamSubmissionRow> Latest);

public sealed record ExamSubmissionRow(string StudentName, string ExamTitle, int EarnedPoints,
    int TotalPoints, DateTimeOffset SubmittedAtUtc, bool AutoSubmitted);

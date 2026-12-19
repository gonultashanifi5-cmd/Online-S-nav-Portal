namespace OnlineSinavPortali.Models;

public sealed class ExamAttempt : BaseEntity
{
    public int StudentId { get; set; }
    public int? ExamId { get; set; }
    public string ExamTitle { get; set; } = "";
    public string CourseName { get; set; } = "";
    public DateTimeOffset? DeadlineUtc { get; set; }
    public string DraftAnswersJson { get; set; } = "{}";
    public DateTimeOffset? SubmittedAtUtc { get; set; }
    public int TotalPoints { get; set; }
    public int EarnedPoints { get; set; }
    public int CorrectCount { get; set; }
    public int WrongCount { get; set; }
    public int BlankCount { get; set; }
    public List<ExamAttemptQuestion> Questions { get; set; } = [];
}

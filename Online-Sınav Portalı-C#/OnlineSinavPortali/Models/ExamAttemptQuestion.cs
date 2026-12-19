namespace OnlineSinavPortali.Models;

public sealed class ExamAttemptQuestion : BaseEntity
{
    public int ExamAttemptId { get; set; }
    public int Position { get; set; }
    public string Text { get; set; } = "";
    public int Points { get; set; }
    public int CorrectOptionPosition { get; set; }
    public string OptionsJson { get; set; } = "";
    public string? PhotoContentType { get; set; }
    public byte[]? PhotoData { get; set; }
}

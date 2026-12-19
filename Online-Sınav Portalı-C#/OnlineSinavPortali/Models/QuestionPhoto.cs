namespace OnlineSinavPortali.Models;

public sealed class QuestionPhoto
{
    public int QuestionId { get; set; }
    public string ContentType { get; set; } = "";
    public byte[] Data { get; set; } = [];
}

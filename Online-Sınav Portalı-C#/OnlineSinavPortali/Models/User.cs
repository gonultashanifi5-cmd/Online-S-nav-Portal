namespace OnlineSinavPortali.Models;

public sealed class User : BaseEntity
{
    public const string AdminRole = "Admin";
    public const string TeacherRole = "Teacher";
    public const string StudentRole = "Student";

    public static bool IsPortalRole(string role) => role is AdminRole or TeacherRole or StudentRole;

    public string UserName { get; set; } = "";
    public string? FullName { get; set; }
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = StudentRole;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? CreatedAtUtc { get; set; }
    public DateTimeOffset? LastLoginAtUtc { get; set; }
    public Guid? SessionVersion { get; set; }
}

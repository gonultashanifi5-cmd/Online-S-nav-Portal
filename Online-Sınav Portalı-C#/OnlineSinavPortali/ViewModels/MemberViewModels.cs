using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using OnlineSinavPortali.Models;

namespace OnlineSinavPortali.ViewModels;

public sealed record MemberRow(
    int Id, string UserName, string? FullName, string Role, bool IsActive,
    DateTimeOffset? CreatedAtUtc, DateTimeOffset? LastLoginAtUtc);

public sealed record MemberListViewModel(string? Search, int CurrentUserId, IReadOnlyList<MemberRow> Members);

public sealed class MemberAccessViewModel
{
    [BindNever]
    public int Id { get; set; }

    [BindNever]
    public string UserName { get; set; } = "";

    [Display(Name = "Rol")]
    [Required(ErrorMessage = "Bir rol seçin.")]
    [AllowedValues(User.AdminRole, User.TeacherRole, User.StudentRole, ErrorMessage = "Geçerli bir rol seçin.")]
    public string Role { get; set; } = "";

    [Display(Name = "Hesap durumu")]
    [Required(ErrorMessage = "Hesap durumunu seçin.")]
    public bool? IsActive { get; set; }

    public Guid? Version { get; set; }
}

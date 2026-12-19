using System.ComponentModel.DataAnnotations;
using OnlineSinavPortali.Authentication;

namespace OnlineSinavPortali.ViewModels;

public sealed class ChangePasswordViewModel : IValidatableObject
{
    [Display(Name = "Mevcut parola")]
    [Required(ErrorMessage = "Mevcut parolanı gir.")]
    [StringLength(128, ErrorMessage = "Mevcut parola en fazla 128 karakter olabilir.")]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = "";

    [Display(Name = "Yeni parola")]
    [Required(ErrorMessage = "Yeni parolanı gir.")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = "";

    [Display(Name = "Yeni parolayı tekrar gir")]
    [Required(ErrorMessage = "Yeni parolanı tekrar gir.")]
    [StringLength(AdminPasswordPolicy.MaxLength, ErrorMessage = "Parola en fazla {1} karakter olabilir.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Yeni parolalar eşleşmiyor.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AdminPasswordPolicy.GetValidationError(NewPassword) is { } error)
        {
            yield return new ValidationResult(error, [nameof(NewPassword)]);
        }
    }
}

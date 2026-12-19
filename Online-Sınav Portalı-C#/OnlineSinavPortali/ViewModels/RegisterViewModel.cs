using System.ComponentModel.DataAnnotations;
using OnlineSinavPortali.Authentication;

namespace OnlineSinavPortali.ViewModels;

public sealed class RegisterViewModel : IValidatableObject
{
    [Display(Name = "Rol")]
    public string? Role { get; set; }

    [Display(Name = "Ad soyad")]
    [Required(ErrorMessage = "Adını ve soyadını gir.")]
    [StringLength(120, ErrorMessage = "Ad soyad en fazla 120 karakter olabilir.")]
    public string FullName { get; set; } = "";

    [Display(Name = "Kullanıcı adı")]
    [Required(ErrorMessage = "Kullanıcı adını gir.")]
    [StringLength(60, MinimumLength = 3, ErrorMessage = "Kullanıcı adı 3 ile 60 karakter arasında olmalı.")]
    [RegularExpression(@"[\p{L}\p{Nd}_.-]+", ErrorMessage = "Kullanıcı adında harf, rakam, nokta, kısa çizgi veya alt çizgi kullan.")]
    public string UserName { get; set; } = "";

    [Display(Name = "Parola")]
    [Required(ErrorMessage = "Parolanı gir.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Display(Name = "Parola tekrar")]
    [Required(ErrorMessage = "Parolanı tekrar gir.")]
    [Compare(nameof(Password), ErrorMessage = "Parolalar eşleşmiyor.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AdminPasswordPolicy.GetValidationError(Password) is { } error)
        {
            yield return new ValidationResult(error, [nameof(Password)]);
        }
    }
}

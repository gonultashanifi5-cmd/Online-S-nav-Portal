using System.Text;

namespace OnlineSinavPortali.Authentication;

public static class AdminPasswordPolicy
{
    public const int MinLength = 8;
    public const int MaxLength = 24;

    public static string? GetValidationError(string password)
    {
        if (password.Length is < MinLength or > MaxLength)
        {
            return $"Yeni parola {MinLength} ile {MaxLength} karakter arasında olmalı.";
        }

        var hasUppercase = false;
        var hasDigit = false;
        foreach (var character in password.EnumerateRunes())
        {
            if (!Rune.IsLetterOrDigit(character))
            {
                return "Parolada yalnızca harf ve rakam kullan.";
            }

            hasUppercase |= Rune.IsUpper(character);
            hasDigit |= Rune.IsDigit(character);
        }

        if (!hasUppercase)
        {
            return "Parola en az bir büyük harf içermeli.";
        }

        return hasDigit ? null : "Parola en az bir rakam içermeli.";
    }
}

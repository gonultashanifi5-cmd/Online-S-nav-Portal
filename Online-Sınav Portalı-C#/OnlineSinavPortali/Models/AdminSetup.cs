using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OnlineSinavPortali.Authentication;
using OnlineSinavPortali.Repositories;

namespace OnlineSinavPortali.Models;

internal static class AdminSetup
{
    public static async Task EnsureCreatedAsync(IServiceProvider services, IConfiguration configuration)
    {
        var userName = configuration["AdminSetup:UserName"]?.Trim();
        var password = configuration["AdminSetup:Password"] ?? "";
        if (string.IsNullOrEmpty(userName) && password.Length == 0)
        {
            return;
        }

        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<GenericRepository<User>>();
        if (await users.Query().AnyAsync(user => user.Role == User.AdminRole))
        {
            return;
        }

        if (string.IsNullOrEmpty(userName) || userName.Length > 60)
        {
            throw new InvalidOperationException("AdminSetup için en fazla 60 karakterli bir kullanıcı adı girin.");
        }

        if (AdminPasswordPolicy.GetValidationError(password) is { } passwordError)
        {
            throw new InvalidOperationException($"AdminSetup parolasını kontrol edin. {passwordError}");
        }

        var admin = new User { UserName = userName, Role = User.AdminRole, CreatedAtUtc = DateTimeOffset.UtcNow };
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        admin.PasswordHash = hasher.HashPassword(admin, password);
        await users.AddAsync(admin);
    }
}

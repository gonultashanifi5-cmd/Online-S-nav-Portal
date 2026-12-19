using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using OnlineSinavPortali.Models;
using OnlineSinavPortali.Repositories;

namespace OnlineSinavPortali.Authentication;

public sealed class AccountCookieEvents(UserRepository users) : CookieAuthenticationEvents
{
    public const string PasswordStampClaim = "password-stamp";
    public const string SessionVersionClaim = "session-version";

    public static string CreatePasswordStamp(string passwordHash) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(passwordHash)));

    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var stamp = context.Principal?.FindFirstValue(PasswordStampClaim);
        if (stamp is not null &&
            int.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
        {
            var user = await users.FindActiveAsync(id);
            if (user is not null && User.IsPortalRole(user.Role) &&
                user.Role == context.Principal?.FindFirstValue(ClaimTypes.Role) &&
                user.SessionVersion?.ToString() == context.Principal?.FindFirstValue(SessionVersionClaim) &&
                stamp == CreatePasswordStamp(user.PasswordHash))
            {
                return;
            }
        }

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(context.Scheme.Name);
    }
}

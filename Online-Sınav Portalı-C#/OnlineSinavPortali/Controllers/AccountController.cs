using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OnlineSinavPortali.Authentication;
using OnlineSinavPortali.Models;
using OnlineSinavPortali.Repositories;
using OnlineSinavPortali.ViewModels;

namespace OnlineSinavPortali.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountController(UserRepository users, UserManager<User> userManager, IPasswordHasher<User> hasher)
    : Controller
{
    private string? CurrentRole => User.FindFirstValue(ClaimTypes.Role);

    [HttpGet]
    public IActionResult Index() => User.Identity?.IsAuthenticated == true ? RedirectToHome(CurrentRole) : RedirectToAction(nameof(Login));

    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        return User.Identity?.IsAuthenticated == true
            ? RedirectToHome(CurrentRole)
            : View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToHome(CurrentRole);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var userName = model.UserName.Trim();
        var user = await userManager.FindByNameAsync(userName);
        if (user is null || !user.IsActive || !Models.User.IsPortalRole(user.Role) ||
            !await userManager.CheckPasswordAsync(user, model.Password) ||
            await users.RecordLoginAsync(user) == 0)
        {
            ModelState.AddModelError("", "Kullanıcı adı veya parola hatalı.");
            return View(model);
        }

        List<Claim> claims =
        [
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.UserName),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim(AccountCookieEvents.PasswordStampClaim, AccountCookieEvents.CreatePasswordStamp(user.PasswordHash))
        ];
        if (user.SessionVersion is Guid sessionVersion)
        {
            claims.Add(new Claim(AccountCookieEvents.SessionVersionClaim, sessionVersion.ToString()));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity));

        var isAdmin = user.Role == Models.User.AdminRole;
        return isAdmin && Url.IsLocalUrl(model.ReturnUrl)
            ? LocalRedirect(model.ReturnUrl)
            : RedirectToHome(user.Role);
    }

    [HttpGet]
    [Authorize(Roles = Models.User.AdminRole)]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost]
    [Authorize(Roles = Models.User.AdminRole)]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (model.Role is not (Models.User.TeacherRole or Models.User.StudentRole))
        {
            ModelState.AddModelError(nameof(model.Role), "Öğretmen veya Öğrenci rolünü seçin.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = new User
        {
            UserName = model.UserName.Trim(),
            FullName = model.FullName.Trim(),
            Role = model.Role!,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        var result = await userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            if (result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.DuplicateUserName)))
            {
                ModelState.AddModelError(nameof(model.UserName), "Bu kullanıcı adı zaten kullanılıyor.");
            }
            else
            {
                ModelState.AddModelError("", "Üye kaydedilemedi. Bilgileri kontrol edip tekrar deneyin.");
            }
            return View(model);
        }

        TempData["Success"] = user.Role == Models.User.TeacherRole
            ? "Yeni öğretmen hesabı oluşturuldu."
            : "Yeni öğrenci hesabı oluşturuldu.";
        return RedirectToAction("Index", "Members");
    }

    [HttpGet]
    [Authorize]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ||
            await users.FindActiveAsync(id) is not { } account)
        {
            await HttpContext.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        if (hasher.VerifyHashedPassword(account, account.PasswordHash, model.CurrentPassword) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(nameof(model.CurrentPassword), "Mevcut parola hatalı.");
            return View(model);
        }

        if (model.CurrentPassword == model.NewPassword)
        {
            ModelState.AddModelError(nameof(model.NewPassword), "Mevcut parolandan farklı bir parola gir.");
            return View(model);
        }

        var newHash = hasher.HashPassword(account, model.NewPassword);
        if (await users.UpdatePasswordAsync(account, newHash) == 0)
        {
            TempData["Error"] = "Parola güncellenemedi. Yeniden giriş yapıp tekrar dene.";
        }
        else
        {
            TempData["Success"] = "Parolan değiştirildi. Yeni parolanla giriş yap.";
        }

        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    [IgnoreAntiforgeryToken]
    public IActionResult Error() => View();

    private RedirectToActionResult RedirectToHome(string? role) =>
        RedirectToAction("Index", role switch
        {
            Models.User.AdminRole => "Admin",
            Models.User.TeacherRole => "Exams",
            _ => "Student"
        });
}

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineSinavPortali.Repositories;
using OnlineSinavPortali.ViewModels;

namespace OnlineSinavPortali.Controllers;

[Authorize(Roles = Models.User.AdminRole)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MembersController(UserRepository users) : Controller
{
    private int CurrentUserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    [HttpGet]
    public async Task<IActionResult> Index(string? search)
    {
        search = search?.Trim();
        var query = users.Query();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(user => user.UserName.Contains(search) ||
                (user.FullName != null && user.FullName.Contains(search)));
        }

        var members = await query.OrderBy(user => user.UserName)
            .Select(user => new MemberRow(user.Id, user.UserName, user.FullName, user.Role, user.IsActive,
                user.CreatedAtUtc, user.LastLoginAtUtc))
            .ToListAsync();

        return View(new MemberListViewModel(search, CurrentUserId, members));
    }

    [HttpGet]
    public async Task<IActionResult> EditAccess(int id)
    {
        if (id == CurrentUserId)
        {
            return Forbid();
        }

        var member = await users.Query().SingleOrDefaultAsync(user => user.Id == id);
        return member is null ? NotFound() : View(new MemberAccessViewModel
        {
            Id = member.Id,
            UserName = member.UserName,
            Role = member.Role,
            IsActive = member.IsActive,
            Version = member.SessionVersion
        });
    }

    [HttpPost]
    public async Task<IActionResult> EditAccess([FromRoute] int id, MemberAccessViewModel model)
    {
        if (id == CurrentUserId)
        {
            return Forbid();
        }

        var member = await users.Query().SingleOrDefaultAsync(user => user.Id == id);
        if (member is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            model.Id = member.Id;
            model.UserName = member.UserName;
            return View(model);
        }

        var isActive = model.IsActive.GetValueOrDefault();
        if (member.Role == model.Role && member.IsActive == isActive)
        {
            return RedirectToAction(nameof(Index));
        }

        if (!await users.UpdateAccessAsync(CurrentUserId, member.Id, model.Role, isActive, model.Version))
        {
            TempData["Error"] = "Yetki kaydedilemedi. Güncel rolü ve durumu kontrol edip tekrar deneyin.";
            return RedirectToAction(nameof(EditAccess), new { id });
        }

        TempData["Success"] = "Üyenin yetkisi güncellendi.";
        return RedirectToAction(nameof(Index));
    }
}

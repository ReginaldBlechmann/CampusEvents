using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Security;
using CampusEvents.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
public class AdminUsersController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<AdminUsersController> _logger;

    public AdminUsersController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        ILogger<AdminUsersController> logger)
    {
        _context = context;
        _userManager = userManager;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        var users = await _context.Users
            .AsNoTracking()
            .OrderBy(u => u.Email)
            .ThenBy(u => u.Id)
            .ToListAsync(cancellationToken);

        var organizedCounts = await _context.Events
            .AsNoTracking()
            .GroupBy(e => e.OrganizerId)
            .Select(g => new { OrganizerId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.OrganizerId, x => x.Count, cancellationToken);

        var registrationCounts = await _context.Registrations
            .AsNoTracking()
            .GroupBy(r => r.UserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count, cancellationToken);

        var rows = new List<AdminUserRoleViewModel>(users.Count);
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            rows.Add(new AdminUserRoleViewModel
            {
                UserId = user.Id,
                Email = user.Email ?? string.Empty,
                DisplayName = user.DisplayName,
                IsOrganizer = roles.Contains(RoleNames.Organizer, StringComparer.OrdinalIgnoreCase),
                IsAdministrator = roles.Contains(RoleNames.Administrator, StringComparer.OrdinalIgnoreCase),
                OrganizedEventCount = organizedCounts.GetValueOrDefault(user.Id, 0),
                RegistrationCount = registrationCounts.GetValueOrDefault(user.Id, 0)
            });
        }

        return View(rows);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GrantOrganizer(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            TempData["ErrorMessage"] = "Select a valid user account.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            TempData["ErrorMessage"] = "The selected user account was not found.";
            return RedirectToAction(nameof(Index));
        }

        if (await _userManager.IsInRoleAsync(user, RoleNames.Organizer))
        {
            TempData["StatusMessage"] = $"{user.Email ?? user.DisplayName} already has the Organizer role.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _userManager.AddToRoleAsync(user, RoleNames.Organizer);
        if (!result.Succeeded)
        {
            _logger.LogInformation(
                "Security action {Action} by {ActorId} on User/{TargetId}: {Outcome}; trace {TraceId}",
                "OrganizerGrant", _userManager.GetUserId(User), user.Id, "Failed", HttpContext.TraceIdentifier);
            TempData["ErrorMessage"] = $"Unable to grant the Organizer role to {user.Email ?? user.DisplayName}.";
            return RedirectToAction(nameof(Index));
        }

        _logger.LogInformation(
            "Security action {Action} by {ActorId} on User/{TargetId}: {Outcome}; trace {TraceId}",
            "OrganizerGrant", _userManager.GetUserId(User), user.Id, "Succeeded", HttpContext.TraceIdentifier);
        TempData["StatusMessage"] = $"Granted Organizer role to {user.Email ?? user.DisplayName}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveOrganizer(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            TempData["ErrorMessage"] = "Select a valid user account.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            TempData["ErrorMessage"] = "The selected user account was not found.";
            return RedirectToAction(nameof(Index));
        }

        if (!await _userManager.IsInRoleAsync(user, RoleNames.Organizer))
        {
            TempData["StatusMessage"] = $"{user.Email ?? user.DisplayName} does not have the Organizer role.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _userManager.RemoveFromRoleAsync(user, RoleNames.Organizer);
        if (!result.Succeeded)
        {
            _logger.LogInformation(
                "Security action {Action} by {ActorId} on User/{TargetId}: {Outcome}; trace {TraceId}",
                "OrganizerRevoke", _userManager.GetUserId(User), user.Id, "Failed", HttpContext.TraceIdentifier);
            TempData["ErrorMessage"] = $"Unable to remove the Organizer role from {user.Email ?? user.DisplayName}.";
            return RedirectToAction(nameof(Index));
        }

        _logger.LogInformation(
            "Security action {Action} by {ActorId} on User/{TargetId}: {Outcome}; trace {TraceId}",
            "OrganizerRevoke", _userManager.GetUserId(User), user.Id, "Succeeded", HttpContext.TraceIdentifier);
        TempData["StatusMessage"] = $"Removed Organizer role from {user.Email ?? user.DisplayName}.";
        return RedirectToAction(nameof(Index));
    }
}

using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Security;
using CampusEvents.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
public class AdminCategoriesController : Controller
{
    private const int MaxCategoryNameLength = 100;

    private readonly ApplicationDbContext _context;
    private readonly ILogger<AdminCategoriesController> _logger;

    public AdminCategoriesController(
        ApplicationDbContext context,
        ILogger<AdminCategoriesController> logger)
    {
        _context = context;
        _logger = logger;
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex)
    {
        if (ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627))
        {
            return true;
        }

        var message = ex.InnerException?.Message ?? ex.Message;
        return message.Contains("IX_Categories_Name", StringComparison.OrdinalIgnoreCase)
            || message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsForeignKeyRestrictViolation(DbUpdateException ex)
    {
        if (ex.InnerException is SqlException sqlEx && sqlEx.Number == 547)
        {
            return true;
        }

        var message = ex.InnerException?.Message ?? ex.Message;
        return message.Contains("FK_Events_Categories_CategoryId", StringComparison.OrdinalIgnoreCase)
            || message.Contains("REFERENCE constraint", StringComparison.OrdinalIgnoreCase);
    }

    private void DetachTrackedEntities()
    {
        foreach (var entry in _context.ChangeTracker.Entries().ToList())
        {
            entry.State = EntityState.Detached;
        }
    }

    private async Task<AdminCategoryListViewModel> BuildListViewModelAsync(
        string newCategoryName = "",
        CancellationToken cancellationToken = default)
    {
        var categories = await _context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ThenBy(c => c.Id)
            .Select(c => new AdminCategoryItemViewModel
            {
                Id = c.Id,
                Name = c.Name,
                EventCount = _context.Events.Count(e => e.CategoryId == c.Id)
            })
            .ToListAsync(cancellationToken);

        return new AdminCategoryListViewModel
        {
            Categories = categories,
            NewCategoryName = newCategoryName
        };
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        var model = await BuildListViewModelAsync(string.Empty, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        AdminCategoryListViewModel model,
        CancellationToken cancellationToken = default)
    {
        var trimmed = (model.NewCategoryName ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            ModelState.AddModelError(nameof(model.NewCategoryName), "Category name is required.");
        }
        else if (trimmed.Length > MaxCategoryNameLength)
        {
            ModelState.AddModelError(
                nameof(model.NewCategoryName),
                $"Category name must be {MaxCategoryNameLength} characters or fewer.");
        }

        if (ModelState.IsValid)
        {
            var duplicateExists = await _context.Categories
                .AsNoTracking()
                .AnyAsync(
                    c => EF.Functions.Collate(c.Name, ApplicationDbContext.CategoryNameCollation) ==
                         EF.Functions.Collate(trimmed, ApplicationDbContext.CategoryNameCollation),
                    cancellationToken);

            if (duplicateExists)
            {
                ModelState.AddModelError(nameof(model.NewCategoryName), "A category with this name already exists.");
            }
        }

        if (!ModelState.IsValid)
        {
            var invalidModel = await BuildListViewModelAsync(model.NewCategoryName ?? string.Empty, cancellationToken);
            return View("Index", invalidModel);
        }

        var category = new Category { Name = trimmed };
        _context.Categories.Add(category);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Administrator created Category {CategoryId} ({Name}).", category.Id, category.Name);
            TempData["StatusMessage"] = $"Category '{category.Name}' was created.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            DetachTrackedEntities();
            ModelState.AddModelError(nameof(model.NewCategoryName), "A category with this name already exists.");
            var invalidModel = await BuildListViewModelAsync(trimmed, cancellationToken);
            return View("Index", invalidModel);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken = default)
    {
        var category = await _context.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (category is null)
        {
            TempData["ErrorMessage"] = "The selected category was not found.";
            return RedirectToAction(nameof(Index));
        }

        var eventCount = await _context.Events.CountAsync(e => e.CategoryId == category.Id, cancellationToken);
        return View(new AdminCategoryEditViewModel
        {
            Id = category.Id,
            Name = category.Name,
            EventCount = eventCount
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        AdminCategoryEditViewModel model,
        CancellationToken cancellationToken = default)
    {
        var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            TempData["ErrorMessage"] = "The selected category was not found.";
            return RedirectToAction(nameof(Index));
        }

        var trimmed = (model.Name ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            ModelState.AddModelError(nameof(model.Name), "Category name is required.");
        }
        else if (trimmed.Length > MaxCategoryNameLength)
        {
            ModelState.AddModelError(
                nameof(model.Name),
                $"Category name must be {MaxCategoryNameLength} characters or fewer.");
        }

        if (ModelState.IsValid)
        {
            var duplicateExists = await _context.Categories
                .AsNoTracking()
                .AnyAsync(
                    c => c.Id != category.Id &&
                         EF.Functions.Collate(c.Name, ApplicationDbContext.CategoryNameCollation) ==
                         EF.Functions.Collate(trimmed, ApplicationDbContext.CategoryNameCollation),
                    cancellationToken);

            if (duplicateExists)
            {
                ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");
            }
        }

        if (!ModelState.IsValid)
        {
            model.Id = category.Id;
            model.EventCount = await _context.Events.CountAsync(e => e.CategoryId == category.Id, cancellationToken);
            return View(model);
        }

        category.Name = trimmed;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Administrator renamed Category {CategoryId} to {Name}.", category.Id, category.Name);
            TempData["StatusMessage"] = $"Category was updated to '{category.Name}'.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            DetachTrackedEntities();
            ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");
            model.Id = id;
            model.EventCount = await _context.Events.CountAsync(e => e.CategoryId == id, cancellationToken);
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
    {
        var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            TempData["ErrorMessage"] = "The selected category was not found.";
            return RedirectToAction(nameof(Index));
        }

        var hasEvents = await _context.Events.AnyAsync(e => e.CategoryId == category.Id, cancellationToken);
        if (hasEvents)
        {
            TempData["ErrorMessage"] = $"Cannot delete '{category.Name}' while events are assigned to it.";
            return RedirectToAction(nameof(Index));
        }

        _context.Categories.Remove(category);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Administrator deleted Category {CategoryId} ({Name}).", category.Id, category.Name);
            TempData["StatusMessage"] = $"Category '{category.Name}' was deleted.";
        }
        catch (DbUpdateException ex) when (IsForeignKeyRestrictViolation(ex))
        {
            DetachTrackedEntities();
            TempData["ErrorMessage"] = $"Cannot delete '{category.Name}' while events are assigned to it.";
        }

        return RedirectToAction(nameof(Index));
    }
}

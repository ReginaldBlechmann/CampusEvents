using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Security;
using CampusEvents.Services;
using CampusEvents.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Controllers;

[Authorize(Roles = RoleNames.Administrator)]
public class AdminController : Controller
{
    private const int DefaultPageSize = 10;
    private static readonly int[] AllowedPageSizes = { 10, 25, 50 };

    private readonly ApplicationDbContext _context;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AdminController> _logger;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminController(
        ApplicationDbContext context,
        TimeProvider timeProvider,
        ILogger<AdminController> logger,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _timeProvider = timeProvider;
        _logger = logger;
        _userManager = userManager;
    }

    private IActionResult InvalidPageSize()
    {
        var model = new ErrorPageViewModel
        {
            Title = "Invalid Page Size",
            Message = "Choose a page size of 10, 25, or 50.",
            ReturnUrl = Url?.Action(nameof(Events), "Admin") ?? "/Admin/Events",
            ReturnLabel = "Return to Event Oversight"
        };
        Response.StatusCode = StatusCodes.Status400BadRequest;
        return View("BadRequest", model);
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetLocalNow().DateTime;

        var organizerRoleId = await _context.Roles
            .AsNoTracking()
            .Where(r => r.Name == RoleNames.Organizer)
            .Select(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var adminRoleId = await _context.Roles
            .AsNoTracking()
            .Where(r => r.Name == RoleNames.Administrator)
            .Select(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var totalUsers = await _context.Users.CountAsync(cancellationToken);
        var organizerCount = organizerRoleId is null
            ? 0
            : await _context.UserRoles.CountAsync(ur => ur.RoleId == organizerRoleId, cancellationToken);
        var administratorCount = adminRoleId is null
            ? 0
            : await _context.UserRoles.CountAsync(ur => ur.RoleId == adminRoleId, cancellationToken);

        var totalCategories = await _context.Categories.CountAsync(cancellationToken);
        var totalEvents = await _context.Events.CountAsync(cancellationToken);
        var publishedEventsCount = await _context.Events.CountAsync(e => e.Status == EventStatus.Published, cancellationToken);
        var upcomingPublishedEventsCount = await _context.Events.CountAsync(
            e => e.Status == EventStatus.Published && e.StartDateTime > now,
            cancellationToken);
        var draftEventsCount = await _context.Events.CountAsync(e => e.Status == EventStatus.Draft, cancellationToken);
        var cancelledEventsCount = await _context.Events.CountAsync(e => e.Status == EventStatus.Cancelled, cancellationToken);
        var totalRegistrations = await _context.Registrations.CountAsync(cancellationToken);

        var model = new AdminDashboardViewModel
        {
            TotalUsers = totalUsers,
            OrganizerCount = organizerCount,
            AdministratorCount = administratorCount,
            TotalCategories = totalCategories,
            TotalEvents = totalEvents,
            PublishedEventsCount = publishedEventsCount,
            UpcomingPublishedEventsCount = upcomingPublishedEventsCount,
            DraftEventsCount = draftEventsCount,
            CancelledEventsCount = cancelledEventsCount,
            TotalRegistrations = totalRegistrations
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Events(
        EventStatus? status,
        string? search,
        int? page,
        int? pageSize,
        CancellationToken cancellationToken = default)
    {
        var pageSizeSupplied = Request?.Query.ContainsKey(nameof(pageSize)) == true;
        if (pageSizeSupplied && (!pageSize.HasValue || !AllowedPageSizes.Contains(pageSize.Value)))
        {
            return InvalidPageSize();
        }

        var currentPageSize = pageSize.GetValueOrDefault(DefaultPageSize);

        IQueryable<Event> query = _context.Events
            .AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.Organizer);

        if (status.HasValue)
        {
            query = query.Where(e => e.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(e =>
                e.Title.Contains(term) ||
                e.Location.Contains(term) ||
                (e.Organizer != null && (
                    (e.Organizer.Email != null && e.Organizer.Email.Contains(term)) ||
                    e.Organizer.DisplayName.Contains(term))));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = (int)Math.Ceiling(totalCount / (double)currentPageSize);
        var currentPage = page.GetValueOrDefault(1);
        if (currentPage < 1) currentPage = 1;
        if (totalPages > 0 && currentPage > totalPages) currentPage = totalPages;
        if (totalPages == 0) currentPage = 1;

        var items = await query
            .OrderBy(e => e.StartDateTime)
            .ThenBy(e => e.Id)
            .Skip((currentPage - 1) * currentPageSize)
            .Take(currentPageSize)
            .Select(e => new AdminEventOversightItemViewModel
            {
                Id = e.Id,
                Title = e.Title,
                Status = e.Status,
                CategoryName = e.Category != null ? e.Category.Name : string.Empty,
                OrganizerEmail = e.Organizer != null ? (e.Organizer.Email ?? string.Empty) : string.Empty,
                OrganizerDisplayName = e.Organizer != null ? e.Organizer.DisplayName : string.Empty,
                Location = e.Location,
                StartDateTime = e.StartDateTime,
                EndDateTime = e.EndDateTime,
                Capacity = e.Capacity,
                CurrentRegistrationCount = _context.Registrations.Count(r => r.EventId == e.Id),
                RemainingCapacity = Math.Max(0, e.Capacity - _context.Registrations.Count(r => r.EventId == e.Id))
            })
            .ToListAsync(cancellationToken);

        return View(new AdminEventOversightViewModel
        {
            Events = items,
            StatusFilter = status,
            Search = search,
            CurrentPage = currentPage,
            PageSize = currentPageSize,
            PageSizeOptions = AllowedPageSizes,
            TotalCount = totalCount,
            TotalPages = totalPages
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelEvent(
        int id,
        EventStatus? status,
        string? search,
        int? page,
        int? pageSize,
        CancellationToken cancellationToken = default)
    {
        var returnRoute = new { status, search, page, pageSize };

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        var eventItem = await EventWriteLock.LoadAsync(_context, id);
        if (eventItem is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View("EventNotFound");
        }
        if (eventItem.Status != EventStatus.Published)
        {
            await transaction.RollbackAsync(cancellationToken);
            TempData["ErrorMessage"] = "Only a Published Event can be cancelled.";
            return RedirectToAction(nameof(Events), returnRoute);
        }
        if (eventItem.StartDateTime <= _timeProvider.GetLocalNow().DateTime)
        {
            await transaction.RollbackAsync(cancellationToken);
            TempData["ErrorMessage"] = "A Published Event can be cancelled only before it starts.";
            return RedirectToAction(nameof(Events), returnRoute);
        }

        eventItem.Status = EventStatus.Cancelled;
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation(
            "Security action {Action} by {ActorId} on Event/{TargetId}: {Outcome}; trace {TraceId}",
            "AdminEventCancel", _userManager.GetUserId(User), eventItem.Id, "Succeeded", HttpContext.TraceIdentifier);
        TempData["StatusMessage"] = $"{eventItem.Title} was cancelled by an Administrator.";

        return RedirectToAction(nameof(Events), returnRoute);
    }
}

using CampusEvents.Models;

namespace CampusEvents.ViewModels;

public class AdminEventOversightViewModel
{
    public IReadOnlyList<AdminEventOversightItemViewModel> Events { get; set; } = Array.Empty<AdminEventOversightItemViewModel>();
    public EventStatus? StatusFilter { get; set; }
    public string? Search { get; set; }
    public int CurrentPage { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public IReadOnlyList<int> PageSizeOptions { get; set; } = new[] { 10, 25, 50 };
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
}

public class AdminEventOversightItemViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public EventStatus Status { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string OrganizerEmail { get; set; } = string.Empty;
    public string OrganizerDisplayName { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public DateTime StartDateTime { get; set; }
    public DateTime EndDateTime { get; set; }
    public int Capacity { get; set; }
    public int CurrentRegistrationCount { get; set; }
    public int RemainingCapacity { get; set; }
}

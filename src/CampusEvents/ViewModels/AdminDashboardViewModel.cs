namespace CampusEvents.ViewModels;

public class AdminDashboardViewModel
{
    public int TotalUsers { get; set; }
    public int OrganizerCount { get; set; }
    public int AdministratorCount { get; set; }
    public int TotalCategories { get; set; }
    public int TotalEvents { get; set; }
    public int PublishedEventsCount { get; set; }
    public int UpcomingPublishedEventsCount { get; set; }
    public int DraftEventsCount { get; set; }
    public int CancelledEventsCount { get; set; }
    public int TotalRegistrations { get; set; }
}

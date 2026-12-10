using CampusEvents.Models;

namespace CampusEvents.ViewModels;

public class EventRegistrationsViewModel
{
    public int EventId { get; set; }
    public string EventTitle { get; set; } = string.Empty;
    public EventStatus EventStatus { get; set; }
    public DateTime StartDateTime { get; set; }
    public DateTime EndDateTime { get; set; }
    public string Location { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public int CurrentRegistrationCount { get; set; }
    public int RemainingCapacity { get; set; }
    public bool IsAdministratorViewer { get; set; }
    public IReadOnlyList<EventRegistrationParticipantViewModel> Participants { get; set; } = Array.Empty<EventRegistrationParticipantViewModel>();
}

public class EventRegistrationParticipantViewModel
{
    public int RegistrationId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
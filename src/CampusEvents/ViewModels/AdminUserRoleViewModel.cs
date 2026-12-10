namespace CampusEvents.ViewModels;

public class AdminUserRoleViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool IsOrganizer { get; set; }
    public bool IsAdministrator { get; set; }
    public int OrganizedEventCount { get; set; }
    public int RegistrationCount { get; set; }
}

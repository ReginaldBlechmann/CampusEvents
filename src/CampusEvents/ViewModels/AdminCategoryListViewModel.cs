namespace CampusEvents.ViewModels;

public class AdminCategoryListViewModel
{
    public IReadOnlyList<AdminCategoryItemViewModel> Categories { get; set; } = Array.Empty<AdminCategoryItemViewModel>();
    public string NewCategoryName { get; set; } = string.Empty;
}

public class AdminCategoryItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int EventCount { get; set; }
}

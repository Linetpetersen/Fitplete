namespace Fitplete.Mobile.Models;

public sealed class MealCatalogItem
{
    public Guid Id { get; set; }
    public MobileMealItemType ItemType { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Brand { get; set; }
    public string DisplayName => string.IsNullOrWhiteSpace(Brand) ? Name : $"{Name} · {Brand}";
    public decimal CaloriesPerUnit { get; set; }
}

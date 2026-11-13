using Fitplete.Domain.Nutrition.Meals;

namespace Fitplete.Application.Nutrition.MealCatalog;

public sealed record MealCatalogItemResponse(
    Guid Id,
    MealItemType ItemType,
    string Name,
    decimal CaloriesPerUnit,
    string? Brand = null);

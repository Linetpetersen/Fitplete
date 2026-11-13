using Fitplete.Domain.Nutrition;
using Fitplete.Domain.Nutrition.Meals;

namespace Fitplete.Application.Nutrition.Meals.DTOs;

public sealed record CreateMealEntryRequest(
    DateOnly Date,
    MealType MealType,
    MealItemType ItemType,
    Guid SourceId,
    decimal Amount,
    bool IsConsumed = false);

public sealed record UpdateMealEntryRequest(
    DateOnly Date,
    MealType MealType,
    decimal Amount,
    bool IsConsumed);

public sealed record MealEntryResponse(
    Guid Id,
    DateOnly Date,
    MealType MealType,
    MealItemType ItemType,
    Guid SourceId,
    string NameSnapshot,
    decimal Amount,
    bool IsConsumed,
    NutritionValues Nutrition);

public sealed record MealDayResponse(
    DateOnly Date,
    IReadOnlyList<MealEntryResponse> Entries,
    NutritionValues PlannedNutrition,
    NutritionValues ConsumedNutrition)
{
    public NutritionValues TotalNutrition { get; init; } = new(0m, 0m, 0m, 0m, 0m);
}

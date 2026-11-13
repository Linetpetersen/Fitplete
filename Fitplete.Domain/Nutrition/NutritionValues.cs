namespace Fitplete.Domain.Nutrition;

public sealed record NutritionValues(
    decimal Calories,
    decimal Protein,
    decimal Carbohydrates,
    decimal Fat,
    decimal Fiber);

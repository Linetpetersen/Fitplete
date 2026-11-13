namespace Fitplete.Application.Nutrition.Goals.DTOs;

public sealed record SaveNutritionGoalRequest(
    decimal Calories,
    decimal Protein,
    decimal Carbohydrates,
    decimal Fat,
    decimal Fiber);

public sealed record NutritionGoalResponse(
    decimal Calories,
    decimal Protein,
    decimal Carbohydrates,
    decimal Fat,
    decimal Fiber,
    bool IsConfigured);

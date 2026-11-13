namespace Fitplete.Application.Nutrition.DTOs;

public sealed record CreateFoodRequest(
    string Name,
    decimal CaloriesPer100g,
    decimal ProteinPer100g,
    decimal CarbohydratesPer100g,
    decimal FatPer100g,
    decimal? FiberPer100g,
    string? Brand = null);

public sealed record UpdateFoodRequest(
    string Name,
    decimal CaloriesPer100g,
    decimal ProteinPer100g,
    decimal CarbohydratesPer100g,
    decimal FatPer100g,
    decimal? FiberPer100g,
    string? Brand = null);

public sealed record FoodResponse(
    Guid Id,
    string Name,
    decimal CaloriesPer100g,
    decimal ProteinPer100g,
    decimal CarbohydratesPer100g,
    decimal FatPer100g,
    decimal? FiberPer100g,
    Guid? CreatedByUserId,
    string? Brand = null);

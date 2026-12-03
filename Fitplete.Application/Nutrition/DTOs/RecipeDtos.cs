using Fitplete.Domain.Nutrition;

namespace Fitplete.Application.Nutrition.DTOs;

public sealed record CreateRecipeRequest(string Name, int Portions);

public sealed record RecipeIngredientInput(Guid FoodId, decimal Grams);

public sealed record SaveCompleteRecipeRequest(
    string Name,
    int Portions,
    IReadOnlyList<RecipeIngredientInput> Ingredients,
    int? Revision = null);

public sealed record UpdateRecipeRequest(string Name, int Portions);

public sealed record AddRecipeIngredientRequest(Guid FoodId, decimal Grams);

public sealed record UpdateRecipeIngredientRequest(decimal Grams);

public sealed record RecipeIngredientResponse(
    Guid FoodId,
    string FoodNameSnapshot,
    decimal Grams,
    decimal CaloriesPer100gSnapshot,
    decimal ProteinPer100gSnapshot,
    decimal CarbohydratesPer100gSnapshot,
    decimal FatPer100gSnapshot,
    decimal? FiberPer100gSnapshot,
    NutritionValues Nutrition);

public sealed record RecipeResponse(
    Guid Id,
    string Name,
    int Portions,
    Guid? CreatedByUserId,
    IReadOnlyList<RecipeIngredientResponse> Ingredients,
    NutritionValues TotalNutrition,
    NutritionValues PerPortionNutrition,
    int Revision = 1);

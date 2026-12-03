using Fitplete.Application.Nutrition.DTOs;
using Fitplete.Application.Nutrition.Exceptions;
using Fitplete.Application.Nutrition.Interfaces;
using Fitplete.Domain.Nutrition;

namespace Fitplete.Application.Nutrition.Services;

public sealed class RecipeService
{
    private readonly IRecipeRepository _recipes;
    private readonly IFoodRepository _foods;

    public RecipeService(IRecipeRepository recipes, IFoodRepository foods)
    {
        _recipes = recipes;
        _foods = foods;
    }

    public async Task<RecipeResponse> CreateAsync(
        CreateRecipeRequest request,
        Guid createdByUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidateUserId(createdByUserId);
        var recipe = new Recipe(request.Name, request.Portions, createdByUserId);

        await _recipes.AddAsync(recipe, cancellationToken);

        return ToResponse(recipe);
    }

    public async Task<RecipeResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        Recipe? recipe = await _recipes.GetByIdAsync(id, cancellationToken);

        if (recipe is null)
        {
            return null;
        }

        return ToResponse(recipe);
    }

    public async Task<IReadOnlyList<RecipeResponse>> SearchAsync(
        string? searchTerm,
        CancellationToken cancellationToken = default)
    {
        string term = searchTerm?.Trim() ?? string.Empty;

        if (term.Length < 2)
        {
            return [];
        }

        IReadOnlyList<Recipe> recipes = await _recipes.SearchAsync(term, cancellationToken);

        List<RecipeResponse> responses = [];

        foreach (Recipe recipe in recipes)
        {
            responses.Add(ToResponse(recipe));
        }

        return responses;
    }

    public async Task<RecipeResponse> CreateCompleteAsync(
        SaveCompleteRecipeRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);
        ValidateCompleteRequest(request);

        var recipe = new Recipe(request.Name, request.Portions, userId);
        List<(Food Food, decimal Grams)> foods = await ResolveNewFoodsAsync(
            request.Ingredients, cancellationToken);

        foreach ((Food food, decimal grams) in foods)
        {
            recipe.AddIngredient(food, grams);
        }

        await _recipes.AddAsync(recipe, cancellationToken);
        return ToResponse(recipe);
    }

    public async Task<RecipeResponse> UpdateCompleteAsync(
        Guid id,
        SaveCompleteRecipeRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ValidateCompleteRequest(request);
        Recipe recipe = await GetRequiredOwnedRecipeAsync(id, userId, cancellationToken);
        ValidateRevision(recipe, request.Revision);

        HashSet<Guid> currentIds = recipe.Ingredients.Select(x => x.FoodId).ToHashSet();
        List<RecipeIngredientInput> additions = request.Ingredients
            .Where(x => !currentIds.Contains(x.FoodId)).ToList();
        List<(Food Food, decimal Grams)> newFoods = await ResolveNewFoodsAsync(
            additions, cancellationToken);

        recipe.UpdateDetails(request.Name, request.Portions);

        HashSet<Guid> selectedIds = request.Ingredients.Select(x => x.FoodId).ToHashSet();
        foreach (Guid oldId in currentIds)
        {
            if (!selectedIds.Contains(oldId))
            {
                recipe.RemoveIngredient(oldId);
            }
        }

        foreach (RecipeIngredientInput ingredient in request.Ingredients)
        {
            if (currentIds.Contains(ingredient.FoodId))
            {
                recipe.ChangeIngredientAmount(ingredient.FoodId, ingredient.Grams);
            }
        }

        foreach ((Food food, decimal grams) in newFoods)
        {
            recipe.AddIngredient(food, grams);
        }

        recipe.IncrementRevision();
        await _recipes.UpdateAsync(recipe, cancellationToken);
        return ToResponse(recipe);
    }

    public async Task<RecipeResponse> UpdateAsync(
        Guid id,
        UpdateRecipeRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Recipe recipe = await GetRequiredOwnedRecipeAsync(id, userId, cancellationToken);
        recipe.UpdateDetails(request.Name, request.Portions);

        recipe.IncrementRevision();
        await _recipes.UpdateAsync(recipe, cancellationToken);

        return ToResponse(recipe);
    }

    public async Task DeleteAsync(Guid id, Guid userId, int? revision = null, CancellationToken cancellationToken = default)
    {
        Recipe recipe = await GetRequiredOwnedRecipeAsync(id, userId, cancellationToken);
        ValidateRevision(recipe, revision);
        await _recipes.DeleteAsync(recipe, cancellationToken);
    }

    public async Task<RecipeResponse> AddIngredientAsync(
        Guid recipeId,
        AddRecipeIngredientRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Recipe recipe = await GetRequiredOwnedRecipeAsync(recipeId, userId, cancellationToken);
        ValidateGrams(request.Grams);
        Food? food = await _foods.GetByIdAsync(request.FoodId, cancellationToken);

        if (food is null)
        {
            throw new KeyNotFoundException("Food was not found.");
        }

        recipe.AddIngredient(food, request.Grams);

        recipe.IncrementRevision();
        await _recipes.UpdateAsync(recipe, cancellationToken);

        return ToResponse(recipe);
    }

    public async Task<RecipeResponse> UpdateIngredientAsync(
        Guid recipeId,
        Guid foodId,
        UpdateRecipeIngredientRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Recipe recipe = await GetRequiredOwnedRecipeAsync(recipeId, userId, cancellationToken);
        ValidateGrams(request.Grams);
        recipe.ChangeIngredientAmount(foodId, request.Grams);

        recipe.IncrementRevision();
        await _recipes.UpdateAsync(recipe, cancellationToken);

        return ToResponse(recipe);
    }

    public async Task<RecipeResponse> RemoveIngredientAsync(
        Guid recipeId,
        Guid foodId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        Recipe recipe = await GetRequiredOwnedRecipeAsync(recipeId, userId, cancellationToken);
        recipe.RemoveIngredient(foodId);

        recipe.IncrementRevision();
        await _recipes.UpdateAsync(recipe, cancellationToken);

        return ToResponse(recipe);
    }

    private static void ValidateUserId(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new UnauthorizedAccessException("A valid user ID is required.");
        }
    }

    private static void ValidateCompleteRequest(SaveCompleteRecipeRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        _ = new Recipe(request.Name, request.Portions);

        if (request.Ingredients is null || request.Ingredients.Count == 0 || request.Ingredients.Count > 200)
        {
            throw new ArgumentException("A recipe requires between 1 and 200 ingredients.");
        }

        var seen = new HashSet<Guid>();
        foreach (RecipeIngredientInput input in request.Ingredients)
        {
            if (input is null || input.FoodId == Guid.Empty || !seen.Add(input.FoodId))
            {
                throw new ArgumentException("Ingredient identifiers must be valid and unique.");
            }

            ValidateGrams(input.Grams);
            if (input.Grams <= 0m || input.Grams > 100000m)
            {
                throw new ArgumentOutOfRangeException(nameof(request), "Grams must be between 0.001 and 100000.");
            }
        }
    }

    private async Task<List<(Food Food, decimal Grams)>> ResolveNewFoodsAsync(
        IReadOnlyList<RecipeIngredientInput> inputs,
        CancellationToken cancellationToken)
    {
        var result = new List<(Food Food, decimal Grams)>(inputs.Count);
        foreach (RecipeIngredientInput input in inputs)
        {
            Food? food = await _foods.GetByIdAsync(input.FoodId, cancellationToken);
            if (food is null)
            {
                throw new KeyNotFoundException("Food was not found.");
            }
            result.Add((food, input.Grams));
        }
        return result;
    }

    private async Task<Recipe> GetRequiredOwnedRecipeAsync(
        Guid id, Guid userId, CancellationToken cancellationToken)
    {
        ValidateUserId(userId);
        Recipe recipe = await GetRequiredRecipeAsync(id, cancellationToken);
        if (recipe.CreatedByUserId != userId)
        {
            throw new RecipeAccessDeniedException();
        }
        return recipe;
    }

    private async Task<Recipe> GetRequiredRecipeAsync(Guid id, CancellationToken cancellationToken)
    {
        Recipe? recipe = await _recipes.GetByIdAsync(id, cancellationToken);

        if (recipe is null)
        {
            throw new KeyNotFoundException("Recipe was not found.");
        }

        return recipe;
    }

    private static RecipeResponse ToResponse(Recipe recipe)
    {
        List<RecipeIngredientResponse> ingredients = [];

        foreach (RecipeIngredient ingredient in recipe.Ingredients.OrderBy(item => item.FoodNameSnapshot))
        {
            ingredients.Add(new RecipeIngredientResponse(
                ingredient.FoodId,
                ingredient.FoodNameSnapshot,
                ingredient.Grams,
                ingredient.CaloriesPer100g,
                ingredient.ProteinPer100g,
                ingredient.CarbohydratesPer100g,
                ingredient.FatPer100g,
                ingredient.FiberPer100g,
                ingredient.CalculateNutrition()));
        }

        return new RecipeResponse(
            recipe.Id,
            recipe.Name,
            recipe.Portions,
            recipe.CreatedByUserId,
            ingredients,
            recipe.CalculateTotalNutrition(),
            recipe.CalculatePerPortionNutrition(),
            recipe.Revision);
    }

    private static void ValidateRevision(Recipe recipe, int? revision)
    {
        if (!revision.HasValue || revision.Value < 1)
            throw new ArgumentException("Opskriftens revision skal angives og være mindst 1.", nameof(revision));
        if (recipe.Revision != revision.Value) throw new RecipeConflictException();
    }

    private static void ValidateGrams(decimal grams)
    {
        if (decimal.Round(grams, 3) != grams)
        {
            throw new ArgumentException("Grams may contain at most three decimal places.", nameof(grams));
        }
    }
}

using Fitplete.Application.Nutrition.MealCatalog;
using Fitplete.Domain.Nutrition;
using Fitplete.Domain.Nutrition.Meals;
using Fitplete.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fitplete.Infrastructure.Repositories;

public sealed class MealCatalogQuery(FitpleteDbContext context) : IMealCatalogQuery
{
    public async Task<IReadOnlyList<MealCatalogItemResponse>> SearchAsync(
        string searchTerm, int limit, CancellationToken cancellationToken = default)
    {
        string term = searchTerm.Trim();
        if (term.Length < 2) return [];
        return await FoodRows(context.Foods.Where(food => food.Name.StartsWith(term) ||
                (food.Brand != null && food.Brand.StartsWith(term))))
            .Concat(RecipeRows(context.Recipes.Where(recipe => recipe.Name.StartsWith(term))))
            .OrderBy(row => row.Name).ThenBy(row => row.Brand).ThenBy(row => row.ItemType).ThenBy(row => row.Id)
            .Take(Math.Clamp(limit, 1, 25))
            .Select(row => new MealCatalogItemResponse(row.Id, row.ItemType, row.Name, row.CaloriesPerUnit, row.Brand))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MealCatalogItemResponse>> GetMyFoodsAsync(
        Guid userId, int skip, int limit, CancellationToken cancellationToken = default) =>
        await FoodRows(context.Foods.Where(food => food.CreatedByUserId == userId))
            .OrderBy(row => row.Name).ThenBy(row => row.Brand).ThenBy(row => row.Id)
            .Skip(Math.Max(0, skip)).Take(Math.Clamp(limit, 1, 25))
            .Select(row => new MealCatalogItemResponse(row.Id, row.ItemType, row.Name, row.CaloriesPerUnit, row.Brand))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MealCatalogItemResponse>> GetMyRecipesAsync(
        Guid userId, int skip, int limit, CancellationToken cancellationToken = default) =>
        await RecipeRows(context.Recipes.Where(recipe => recipe.CreatedByUserId == userId))
            .OrderBy(row => row.Name).ThenBy(row => row.Id)
            .Skip(Math.Max(0, skip)).Take(Math.Clamp(limit, 1, 25))
            .Select(row => new MealCatalogItemResponse(row.Id, row.ItemType, row.Name, row.CaloriesPerUnit, row.Brand))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MealCatalogItemResponse>> GetRecentAsync(
        Guid userId, int limit, CancellationToken cancellationToken = default)
    {
        var latest = context.MealEntries.AsNoTracking()
            .Where(entry => entry.UserId == userId)
            .GroupBy(entry => new { entry.ItemType, entry.SourceId })
            .Select(group => new
            {
                group.Key.ItemType, group.Key.SourceId,
                LastAddedAtUtc = group.Max(entry => entry.CreatedAtUtc)
            });
        var available = FoodRows(context.Foods).Concat(RecipeRows(context.Recipes));
        // Filter unavailable sources before limiting the list.
        return await latest.Join(available,
                history => new { history.ItemType, Id = history.SourceId },
                row => new { row.ItemType, row.Id },
                (history, row) => new { history.LastAddedAtUtc, Row = row })
            .OrderByDescending(result => result.LastAddedAtUtc)
            .ThenBy(result => result.Row.ItemType).ThenBy(result => result.Row.Id)
            .Take(Math.Clamp(limit, 1, 25))
            .Select(result => new MealCatalogItemResponse(result.Row.Id, result.Row.ItemType,
                result.Row.Name, result.Row.CaloriesPerUnit, result.Row.Brand))
            .ToListAsync(cancellationToken);
    }

    private sealed class CatalogRow
    {
        public Guid Id { get; init; }
        public MealItemType ItemType { get; init; }
        public string Name { get; init; } = string.Empty;
        public string? Brand { get; init; }
        public decimal CaloriesPerUnit { get; init; }
    }

    private static IQueryable<CatalogRow> FoodRows(IQueryable<Food> foods) =>
        foods.AsNoTracking().Select(food => new CatalogRow
        {
            Id = food.Id, ItemType = MealItemType.Food, Name = food.Name, Brand = food.Brand,
            CaloriesPerUnit = food.CaloriesPer100g
        });

    private static IQueryable<CatalogRow> RecipeRows(IQueryable<Recipe> recipes) =>
        recipes.AsNoTracking().Where(recipe => recipe.Ingredients.Any())
            .Select(recipe => new CatalogRow
            {
                Id = recipe.Id, ItemType = MealItemType.Recipe, Name = recipe.Name, Brand = null,
                CaloriesPerUnit = recipe.Ingredients.Sum(ingredient => ingredient.CaloriesPer100g * ingredient.Grams / 100m)
                    / recipe.Portions
            });
}

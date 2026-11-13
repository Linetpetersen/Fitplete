namespace Fitplete.Application.Nutrition.MealCatalog;

public interface IMealCatalogQuery
{
    Task<IReadOnlyList<MealCatalogItemResponse>> SearchAsync(
        string searchTerm,
        int limit,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MealCatalogItemResponse>> GetMyFoodsAsync(
        Guid userId,
        int skip,
        int limit,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MealCatalogItemResponse>> GetMyRecipesAsync(
        Guid userId,
        int skip,
        int limit,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MealCatalogItemResponse>> GetRecentAsync(
        Guid userId,
        int limit,
        CancellationToken cancellationToken = default);
}

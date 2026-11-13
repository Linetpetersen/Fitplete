using Fitplete.Mobile.Models;

namespace Fitplete.Mobile.Services;

public sealed class MealCatalogApiService
{
    private readonly AccountApiService _account;

    public MealCatalogApiService(AccountApiService account)
    {
        _account = account;
    }

    public async Task<IReadOnlyList<MealCatalogItem>> SearchAsync(
        string query,
        int take = 20)
    {
        string term = query.Trim();

        if (term.Length < 2)
        {
            return [];
        }

        string escaped = Uri.EscapeDataString(term);

        return await _account.SendAuthorizedJsonAsync<List<MealCatalogItem>>(
            HttpMethod.Get,
            $"api/meal-catalog/search?q={escaped}&take={Math.Clamp(take, 1, 25)}");
    }

    public async Task<IReadOnlyList<MealCatalogItem>> GetRecentAsync(
        int take = 20)
    {
        return await _account.SendAuthorizedJsonAsync<List<MealCatalogItem>>(
            HttpMethod.Get,
            $"api/meal-catalog/recent?take={Math.Clamp(take, 1, 25)}");
    }

    public async Task<IReadOnlyList<MealCatalogItem>> GetMyFoodsAsync(
        int skip = 0,
        int take = 20)
    {
        return await _account.SendAuthorizedJsonAsync<List<MealCatalogItem>>(
            HttpMethod.Get,
            $"api/meal-catalog/my-foods?skip={Math.Max(0, skip)}&take={Math.Clamp(take, 1, 25)}");
    }

    public async Task<IReadOnlyList<MealCatalogItem>> GetMyRecipesAsync(
        int skip = 0,
        int take = 20)
    {
        return await _account.SendAuthorizedJsonAsync<List<MealCatalogItem>>(
            HttpMethod.Get,
            $"api/meal-catalog/my-recipes?skip={Math.Max(0, skip)}&take={Math.Clamp(take, 1, 25)}");
    }
}

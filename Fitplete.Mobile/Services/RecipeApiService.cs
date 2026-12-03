using Fitplete.Mobile.Models;

namespace Fitplete.Mobile.Services;

public sealed class RecipeApiService
{
    private readonly AccountApiService _account;

    public RecipeApiService(AccountApiService account)
    {
        _account = account;
    }

    public async Task<IReadOnlyList<RecipeItem>> SearchAsync(string? searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm) || searchTerm.Trim().Length < 2)
        {
            return [];
        }

        string url = "api/recipes";

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            url += "?search=" + Uri.EscapeDataString(searchTerm.Trim());
        }

        List<RecipeItem> recipes = await _account.SendAuthorizedJsonAsync<List<RecipeItem>>(
            HttpMethod.Get, url);

        return recipes;
    }

    public async Task<RecipeItem> CreateCompleteAsync(CompleteRecipeRequest request)
    {
        return await _account.SendAuthorizedJsonAsync<RecipeItem>(
            HttpMethod.Post, "api/recipes", request);
    }

    public async Task<RecipeItem> UpdateCompleteAsync(Guid id, CompleteRecipeRequest request)
    {
        return await _account.SendAuthorizedJsonAsync<RecipeItem>(
            HttpMethod.Put, $"api/recipes/{id}", request);
    }

    public async Task<RecipeItem> GetByIdAsync(Guid id)
    {
        return await _account.SendAuthorizedJsonAsync<RecipeItem>(
            HttpMethod.Get, $"api/recipes/{id}");
    }

    public async Task DeleteAsync(Guid id, int revision)
    {
        await _account.SendAuthorizedNoContentAsync(
            HttpMethod.Delete, $"api/recipes/{id}?revision={revision}");
    }
}

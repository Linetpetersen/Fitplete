using System.Globalization;
using Fitplete.Mobile.Models;

namespace Fitplete.Mobile.Services;

public sealed class FoodApiService
{
    private readonly AccountApiService _account;

    public FoodApiService(AccountApiService account)
    {
        _account = account;
    }

    public async Task<IReadOnlyList<FoodItem>> SearchAsync(
        string? searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm) || searchTerm.Trim().Length < 2)
        {
            return [];
        }

        string term = Uri.EscapeDataString(searchTerm.Trim());
        string url = $"api/foods?search={term}";

        List<FoodItem> foods =
            await _account.SendAuthorizedJsonAsync<List<FoodItem>>(
                HttpMethod.Get,
                url);

        return foods;
    }

    public async Task<FoodItem> GetByIdAsync(Guid id)
    {
        return await _account.SendAuthorizedJsonAsync<FoodItem>(
            HttpMethod.Get,
            $"api/foods/{id}");
    }

    public async Task<FoodItem> CreateAsync(FoodForm request)
    {
        return await _account.SendAuthorizedJsonAsync<FoodItem>(
            HttpMethod.Post,
            "api/foods",
            request);
    }

    public async Task<FoodItem> UpdateAsync(
        Guid id,
        FoodForm request)
    {
        return await _account.SendAuthorizedJsonAsync<FoodItem>(
            HttpMethod.Put,
            $"api/foods/{id}",
            request);
    }

    public async Task DeleteAsync(Guid id)
    {
        await _account.SendAuthorizedNoContentAsync(
            HttpMethod.Delete,
            $"api/foods/{id}");
    }

    public async Task<NutritionResult> CalculateAsync(
        Guid id,
        decimal grams)
    {
        string amount = grams.ToString(
            CultureInfo.InvariantCulture);

        return await _account.SendAuthorizedJsonAsync<NutritionResult>(
            HttpMethod.Get,
            $"api/foods/{id}/nutrition?grams={amount}");
    }
}

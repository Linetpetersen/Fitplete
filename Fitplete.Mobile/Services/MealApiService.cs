using System.Globalization;
using Fitplete.Mobile.Models;

namespace Fitplete.Mobile.Services;

public sealed class MealApiService
{
    private readonly AccountApiService _account;

    public MealApiService(AccountApiService account)
    {
        _account = account;
    }

    public async Task<MealDayItem> GetDayAsync(DateOnly date)
    {
        string formatted = FormatDate(date);

        return await _account.SendAuthorizedJsonAsync<MealDayItem>(
            HttpMethod.Get,
            $"api/meals/day?date={formatted}");
    }

    public async Task<IReadOnlyList<MealEntryItem>> GetRangeAsync(
        DateOnly from,
        DateOnly to)
    {
        string fromText = FormatDate(from);
        string toText = FormatDate(to);

        return await _account.SendAuthorizedJsonAsync<List<MealEntryItem>>(
            HttpMethod.Get,
            $"api/meals?from={fromText}&to={toText}");
    }

    public async Task<MealEntryItem> CreateAsync(CreateMobileMealRequest request)
    {
        return await _account.SendAuthorizedJsonAsync<MealEntryItem>(
            HttpMethod.Post,
            "api/meals",
            request);
    }

    public async Task<MealEntryItem> UpdateAsync(
        Guid id,
        UpdateMobileMealRequest request)
    {
        return await _account.SendAuthorizedJsonAsync<MealEntryItem>(
            HttpMethod.Put,
            $"api/meals/{id}",
            request);
    }

    public async Task DeleteAsync(Guid id)
    {
        await _account.SendAuthorizedNoContentAsync(
            HttpMethod.Delete,
            $"api/meals/{id}");
    }

    private static string FormatDate(DateOnly date)
    {
        return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}

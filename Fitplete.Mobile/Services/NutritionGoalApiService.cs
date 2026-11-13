using Fitplete.Mobile.Models;

namespace Fitplete.Mobile.Services;

public sealed class NutritionGoalApiService
{
    private readonly AccountApiService _account;

    public NutritionGoalApiService(AccountApiService account)
    {
        _account = account;
    }

    public async Task<NutritionGoalItem> GetAsync()
    {
        return await _account.SendAuthorizedJsonAsync<NutritionGoalItem>(
            HttpMethod.Get,
            "api/nutrition/goals");
    }

    public async Task<NutritionGoalItem> SaveAsync(NutritionGoalForm request)
    {
        return await _account.SendAuthorizedJsonAsync<NutritionGoalItem>(
            HttpMethod.Put,
            "api/nutrition/goals",
            request);
    }
}

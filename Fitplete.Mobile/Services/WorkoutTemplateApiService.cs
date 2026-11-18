using Fitplete.Mobile.Models;
using System.Globalization;

namespace Fitplete.Mobile.Services;

public sealed class WorkoutTemplateApiService
{
    private readonly AccountApiService _account;

    public WorkoutTemplateApiService(AccountApiService account)
    {
        _account = account;
    }

    public async Task<WorkoutTemplatePage> GetPageAsync(int page)
    {
        return await _account.SendAuthorizedJsonAsync<WorkoutTemplatePage>(
            HttpMethod.Get, $"api/workout-templates?page={page.ToString(CultureInfo.InvariantCulture)}");
    }

    public async Task<WorkoutTemplateItem> GetByIdAsync(Guid id)
    {
        return await _account.SendAuthorizedJsonAsync<WorkoutTemplateItem>(
            HttpMethod.Get, $"api/workout-templates/{id}");
    }

    public async Task<WorkoutTemplateItem> CreateAsync(SaveWorkoutTemplateRequest request)
    {
        return await _account.SendAuthorizedJsonAsync<WorkoutTemplateItem>(
            HttpMethod.Post, "api/workout-templates", request);
    }

    public async Task<WorkoutTemplateItem> UpdateAsync(Guid id, SaveWorkoutTemplateRequest request)
    {
        return await _account.SendAuthorizedJsonAsync<WorkoutTemplateItem>(
            HttpMethod.Put, $"api/workout-templates/{id}", request);
    }

    public async Task<WorkoutTemplateItem> DuplicateAsync(Guid id)
    {
        return await _account.SendAuthorizedJsonAsync<WorkoutTemplateItem>(
            HttpMethod.Post, $"api/workout-templates/{id}/duplicate");
    }

    public async Task DeleteAsync(Guid id, int revision)
    {
        await _account.SendAuthorizedNoContentAsync(
            HttpMethod.Delete, $"api/workout-templates/{id}?revision={revision.ToString(CultureInfo.InvariantCulture)}");
    }
}

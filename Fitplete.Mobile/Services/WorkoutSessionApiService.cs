using System.Globalization;
using System.Net;
using Fitplete.Mobile.Models;

namespace Fitplete.Mobile.Services;

public sealed class WorkoutSessionApiService
{
    private readonly AccountApiService _account;

    public WorkoutSessionApiService(AccountApiService account)
    {
        _account = account;
    }

    public Task<WorkoutTrainingProfile> GetProfileAsync(int page) =>
        _account.SendAuthorizedJsonAsync<WorkoutTrainingProfile>(HttpMethod.Get,
            $"api/workout-sessions/profile?page={page.ToString(CultureInfo.InvariantCulture)}");

    public async Task<WorkoutSessionItem?> GetActiveAsync()
    {
        try
        {
            return await _account.SendAuthorizedJsonAsync<WorkoutSessionItem>(
                HttpMethod.Get, "api/workout-sessions/active");
        }
        catch (ApiRequestException exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<WorkoutSessionItem> GetAsync(Guid id)
    {
        return await _account.SendAuthorizedJsonAsync<WorkoutSessionItem>(
            HttpMethod.Get, $"api/workout-sessions/{id}");
    }

    public async Task<List<WorkoutSessionSummary>> GetCompletedForDateAsync(DateOnly date)
    {
        string formatted = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return await _account.SendAuthorizedJsonAsync<List<WorkoutSessionSummary>>(
            HttpMethod.Get, $"api/workout-sessions/day?date={formatted}");
    }

    public async Task<List<WorkoutCalendarEntryItem>> GetCalendarAsync(DateOnly from, DateOnly to)
    {
        string start = from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string end = to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return await _account.SendAuthorizedJsonAsync<List<WorkoutCalendarEntryItem>>(
            HttpMethod.Get, $"api/workout-sessions/calendar?from={start}&to={end}");
    }

    public async Task<WorkoutHistoryPage> GetHistoryAsync(int page)
    {
        return await _account.SendAuthorizedJsonAsync<WorkoutHistoryPage>(
            HttpMethod.Get, $"api/workout-sessions/history?page={page}");
    }

    public async Task<List<WorkoutExerciseProgressItem>> GetProgressAsync(Guid id)
    {
        return await _account.SendAuthorizedJsonAsync<List<WorkoutExerciseProgressItem>>(
            HttpMethod.Get, $"api/workout-sessions/{id}/progress");
    }

    public async Task<WorkoutSessionItem> RepeatAsync(Guid id, DateOnly date)
    {
        return await _account.SendAuthorizedJsonAsync<WorkoutSessionItem>(
            HttpMethod.Post, $"api/workout-sessions/{id}/repeat",
            new RepeatWorkoutSessionRequest(date));
    }

    public async Task<WorkoutSessionItem> EditCompletedAsync(Guid id, SaveWorkoutSessionRequest request)
    {
        return await _account.SendAuthorizedJsonAsync<WorkoutSessionItem>(
            HttpMethod.Put, $"api/workout-sessions/{id}/completed", request);
    }

    public async Task DeleteCompletedAsync(Guid id, int revision)
    {
        await _account.SendAuthorizedNoContentAsync(
            HttpMethod.Delete, $"api/workout-sessions/{id}/completed?revision={revision}");
    }

    public async Task<WorkoutSessionItem> StartAsync(StartWorkoutSessionRequest request)
    {
        return await _account.SendAuthorizedJsonAsync<WorkoutSessionItem>(
            HttpMethod.Post, "api/workout-sessions/start", request);
    }

    public async Task<WorkoutSessionItem> SaveAsync(Guid id, SaveWorkoutSessionRequest request)
    {
        return await _account.SendAuthorizedJsonAsync<WorkoutSessionItem>(
            HttpMethod.Put, $"api/workout-sessions/{id}", request);
    }

    public async Task<WorkoutSessionItem> FinishAsync(Guid id, int revision, bool updateTemplate = false)
    {
        return await _account.SendAuthorizedJsonAsync<WorkoutSessionItem>(
            HttpMethod.Post, $"api/workout-sessions/{id}/finish",
            new FinishWorkoutSessionRequest(revision, updateTemplate));
    }

    public async Task DiscardAsync(Guid id, int revision)
    {
        await _account.SendAuthorizedNoContentAsync(
            HttpMethod.Delete, $"api/workout-sessions/{id}?revision={revision}");
    }
}

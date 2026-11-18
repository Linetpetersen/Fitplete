using System.Globalization;
using Fitplete.Mobile.Models;

namespace Fitplete.Mobile.Services;

public sealed class ExerciseApiService
{
    private readonly AccountApiService _account;

    public ExerciseApiService(AccountApiService account)
    {
        _account = account;
    }

    public async Task<ExerciseSearchPage> SearchAsync(
        string? searchTerm,
        bool mineOnly,
        MuscleGroupOption? group,
        int page)
    {
        if (mineOnly)
        {
            searchTerm = null;
            group = null;
        }
        string term = searchTerm?.Trim() ?? string.Empty;
        if (term.Length == 1 || (!mineOnly && term.Length == 0 && group is null))
            return new ExerciseSearchPage { Page = page };

        var parameters = new List<string>
        {
            $"mine={mineOnly.ToString().ToLowerInvariant()}",
            $"page={page.ToString(CultureInfo.InvariantCulture)}"
        };

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            parameters.Add($"search={Uri.EscapeDataString(searchTerm.Trim())}");
        }

        if (group.HasValue)
        {
            parameters.Add($"muscleGroup={((int)group.Value).ToString(CultureInfo.InvariantCulture)}");
        }

        return await _account.SendAuthorizedJsonAsync<ExerciseSearchPage>(
            HttpMethod.Get,
            $"api/exercises?{string.Join("&", parameters)}");
    }

    public Task<ExerciseSearchPage> GetLibraryAsync(string? search, MuscleGroupOption? group, int page)
    {
        string term = search?.Trim() ?? string.Empty;
        if (term.Length == 1) return Task.FromResult(new ExerciseSearchPage { Page = page });
        string url = $"api/exercises/library?page={page.ToString(CultureInfo.InvariantCulture)}";
        if (term.Length > 0) url += $"&search={Uri.EscapeDataString(term)}";
        if (group.HasValue) url += $"&muscleGroup={((int)group.Value).ToString(CultureInfo.InvariantCulture)}";
        return _account.SendAuthorizedJsonAsync<ExerciseSearchPage>(HttpMethod.Get, url);
    }

    public async Task<ExerciseItem> GetAsync(Guid id)
    {
        return await _account.SendAuthorizedJsonAsync<ExerciseItem>(
            HttpMethod.Get,
            $"api/exercises/{id}");
    }

    public async Task<ExerciseItem> CreateAsync(ExerciseForm request)
    {
        return await _account.SendAuthorizedJsonAsync<ExerciseItem>(
            HttpMethod.Post,
            "api/exercises",
            request);
    }

    public async Task<ExerciseItem> UpdateAsync(Guid id, ExerciseForm request)
    {
        return await _account.SendAuthorizedJsonAsync<ExerciseItem>(
            HttpMethod.Put,
            $"api/exercises/{id}",
            request);
    }

    public async Task DeleteAsync(Guid id)
    {
        await _account.SendAuthorizedNoContentAsync(
            HttpMethod.Delete,
            $"api/exercises/{id}");
    }
}

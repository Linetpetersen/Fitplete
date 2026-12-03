using Fitplete.Mobile.Models;

namespace Fitplete.Mobile.Services;

public sealed class CycleApiService(AccountApiService account)
{
    public Task<CycleSymptomOutlookItem> GetSymptomOutlookAsync() => account.SendAuthorizedJsonAsync<CycleSymptomOutlookItem>(
        HttpMethod.Get, "api/cycle/symptom-outlook");
    public Task<CycleOverviewItem> GetAsync(DateOnly date) => account.SendAuthorizedJsonAsync<CycleOverviewItem>(
        HttpMethod.Get, $"api/cycle?date={CycleLabels.Iso(date)}");
    public Task<CycleStatisticsItem> GetStatisticsAsync() => account.SendAuthorizedJsonAsync<CycleStatisticsItem>(
        HttpMethod.Get, "api/cycle/statistics");
    public Task<CyclePeriodPage> GetPeriodsAsync(int page = 1) => account.SendAuthorizedJsonAsync<CyclePeriodPage>(
        HttpMethod.Get, $"api/cycle/periods?page={page}");
    public Task<CyclePeriodEditItem> GetPeriodAsync(Guid id) => account.SendAuthorizedJsonAsync<CyclePeriodEditItem>(
        HttpMethod.Get, $"api/cycle/periods/{id}");
    public Task<List<CycleCalendarItem>> GetCalendarAsync(DateOnly from, DateOnly to) => account.SendAuthorizedJsonAsync<List<CycleCalendarItem>>(
        HttpMethod.Get, $"api/cycle/calendar?from={CycleLabels.Iso(from)}&to={CycleLabels.Iso(to)}");
    public Task<CycleSaveResult> SaveSettingsAsync(SaveCycleSettings request) => account.SendAuthorizedJsonAsync<CycleSaveResult>(
        HttpMethod.Put, "api/cycle/settings", request);
    public Task<CycleSaveResult> SavePeriodAsync(Guid? id, SaveCyclePeriod request) => account.SendAuthorizedJsonAsync<CycleSaveResult>(
        id.HasValue ? HttpMethod.Put : HttpMethod.Post, id.HasValue ? $"api/cycle/periods/{id}" : "api/cycle/periods", request);
    public Task<CycleSaveResult> StartPeriodAsync(StartCyclePeriod request) => account.SendAuthorizedJsonAsync<CycleSaveResult>(
        HttpMethod.Post, "api/cycle/periods/start", request);
    public Task<CycleSaveResult> StopPeriodAsync(Guid id, StopCyclePeriod request) => account.SendAuthorizedJsonAsync<CycleSaveResult>(
        HttpMethod.Post, $"api/cycle/periods/{id}/stop", request);
    public Task<CycleSaveResult> DeletePeriodAsync(Guid id, int revision) => account.SendAuthorizedJsonAsync<CycleSaveResult>(
        HttpMethod.Delete, $"api/cycle/periods/{id}?revision={revision}");
    public Task<CycleSaveResult> SaveDayAsync(DateOnly date, SaveCycleDay request) => account.SendAuthorizedJsonAsync<CycleSaveResult>(
        HttpMethod.Put, $"api/cycle/days/{CycleLabels.Iso(date)}", request);
}

using Fitplete.Mobile.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Fitplete.Mobile.Services;

public sealed class FitpleteCalendarDataService : ICalendarDataService
{
    private readonly NutritionCalendarDataService _nutrition;
    private readonly WorkoutSessionApiService _sessions;
    private readonly CycleApiService _cycle;
    private readonly ILogger<FitpleteCalendarDataService> _logger;

    public FitpleteCalendarDataService(
        NutritionCalendarDataService nutrition,
        WorkoutSessionApiService sessions,
        CycleApiService cycle,
        ILogger<FitpleteCalendarDataService>? logger = null)
    {
        _nutrition = nutrition;
        _sessions = sessions;
        _cycle = cycle;
        _logger = logger ?? NullLogger<FitpleteCalendarDataService>.Instance;
    }

    public async Task<IReadOnlyList<CalendarEntry>> GetEntriesAsync(
        DateOnly from, DateOnly to,
        CancellationToken cancellationToken = default)
    {
        CalendarLoadResult result = await GetLoadResultAsync(from, to, cancellationToken);
        if (result.FailedAreas.Count > 0)
            throw new HttpRequestException("Kalenderregistreringer kunne ikke indlæses fuldstændigt.");
        return result.Entries;
    }

    public async Task<CalendarLoadResult> GetLoadResultAsync(DateOnly from, DateOnly to,
        CancellationToken cancellationToken = default)
    {
        var entries = new List<CalendarEntry>();
        var failedAreas = new List<CalendarArea>();
        await LoadAreaAsync(CalendarArea.Nutrition, () => _nutrition.GetEntriesAsync(from, to, cancellationToken));
        await LoadAreaAsync(CalendarArea.Training, () => GetTrainingAsync(from, to));
        await LoadAreaAsync(CalendarArea.Cycle, () => GetCycleAsync(from, to));
        cancellationToken.ThrowIfCancellationRequested();
        return new(entries, failedAreas);

        async Task LoadAreaAsync(CalendarArea area, Func<Task<IReadOnlyList<CalendarEntry>>> load)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var areaEntries = await load();
                cancellationToken.ThrowIfCancellationRequested();
                entries.AddRange(areaEntries);
            }
            // Native Android transports can throw platform-specific exceptions on a broken connection.
            catch (Exception error) when (!cancellationToken.IsCancellationRequested)
            {
                failedAreas.Add(area);
                _logger.LogWarning(error, "Kalenderområdet {CalendarArea} kunne ikke indlæses.", area);
            }
        }
    }

    private async Task<IReadOnlyList<CalendarEntry>> GetTrainingAsync(DateOnly from, DateOnly to)
    {
        IReadOnlyList<WorkoutCalendarEntryItem> training = await _sessions.GetCalendarAsync(from, to);
        var entries = new List<CalendarEntry>();
        foreach (WorkoutCalendarEntryItem workout in training)
        {
            string status = workout.Status == WorkoutSessionState.Completed
                ? "Gennemført"
                : "Igangværende";
            string completedSets = workout.CompletedSetCount == 1
                ? "1 færdigt sæt"
                : $"{workout.CompletedSetCount} færdige sæt";
            entries.Add(new CalendarEntry(
                workout.WorkoutDate,
                CalendarArea.Training,
                workout.Title,
                $"{completedSets} · {status}"));
        }
        return entries;
    }

    private async Task<IReadOnlyList<CalendarEntry>> GetCycleAsync(DateOnly from, DateOnly to)
    {
        IReadOnlyList<CycleCalendarItem> cycle = await _cycle.GetCalendarAsync(from, to);
        var entries = new List<CalendarEntry>();
        foreach (var day in cycle.Where(d => !d.IsEstimate || d.Menstruation))
        {
            bool hasEvents = day.Symptoms != CycleSymptomOption.None || (day.Moods?.Count ?? 0) > 0 || day.Mood.HasValue || day.Bleeding.HasValue || day.HasNote;
            bool metadataOnly = !day.Menstruation && !hasEvents;
            string title = day.IsEstimate ? "Forventet menstruation" : day.Menstruation ? "Menstruation" : "Begivenheder";
            string details = CycleLabels.DaySummary(day.Symptoms, day.Mood, day.Moods, day.Bleeding, day.HasNote);
            if (day.IsEstimate)
                details = string.IsNullOrWhiteSpace(details) ? "Beregnet ud fra din cykluslængde" : details + " · Forventet menstruation";
            if (day.IsProjectedPeriod)
                details = string.IsNullOrWhiteSpace(details) ? "Forventet menstruationsdag" : details + " · Forventet menstruationsdag";
            entries.Add(new CalendarEntry(day.Date, CalendarArea.Cycle, title,
                string.IsNullOrWhiteSpace(details) ? "Registreret" : details, IsEstimate: day.IsEstimate,
                IsMenstruationDay: day.Menstruation, IsProjectedPeriod: day.IsProjectedPeriod,
                CycleDay: day.CycleDay, IsCycleDayEstimated: day.IsCycleDayEstimated,
                IsMetadataOnly: metadataOnly, HasRecordedCycleEvents: hasEvents));
        }
        return entries;
    }
}

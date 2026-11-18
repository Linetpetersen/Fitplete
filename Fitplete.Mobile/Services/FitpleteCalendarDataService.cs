using Fitplete.Mobile.Models;

namespace Fitplete.Mobile.Services;

public sealed class FitpleteCalendarDataService : ICalendarDataService
{
    private readonly NutritionCalendarDataService _nutrition;
    private readonly WorkoutSessionApiService _sessions;

    public FitpleteCalendarDataService(
        NutritionCalendarDataService nutrition,
        WorkoutSessionApiService sessions)
    {
        _nutrition = nutrition;
        _sessions = sessions;
    }

    public async Task<IReadOnlyList<CalendarEntry>> GetEntriesAsync(
        DateOnly from, DateOnly to,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<CalendarEntry> nutrition = await _nutrition.GetEntriesAsync(
            from, to, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<WorkoutCalendarEntryItem> training = await _sessions.GetCalendarAsync(from, to);
        cancellationToken.ThrowIfCancellationRequested();

        var entries = new List<CalendarEntry>(nutrition);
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
}

namespace Fitplete.Mobile.Models;

public enum CalendarArea
{
    Nutrition,
    Training,
    Cycle,
    Habits
}

public sealed record CalendarEntry(
    DateOnly Date,
    CalendarArea Area,
    string Title,
    string? Details = null,
    decimal? Calories = null,
    bool IsEstimate = false,
    bool IsMenstruationDay = false,
    bool IsProjectedPeriod = false,
    int? CycleDay = null,
    bool IsCycleDayEstimated = false,
    bool IsMetadataOnly = false,
    bool HasRecordedCycleEvents = false);

public sealed record CalendarLoadResult(
    IReadOnlyList<CalendarEntry> Entries,
    IReadOnlyList<CalendarArea> FailedAreas);

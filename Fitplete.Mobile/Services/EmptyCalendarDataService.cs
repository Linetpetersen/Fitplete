using Fitplete.Mobile.Models;

namespace Fitplete.Mobile.Services;

public sealed class EmptyCalendarDataService : ICalendarDataService
{
    public Task<IReadOnlyList<CalendarEntry>> GetEntriesAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<CalendarEntry> entries = [];

        return Task.FromResult(entries);
    }
}

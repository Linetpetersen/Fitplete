using Fitplete.Mobile.Models;

namespace Fitplete.Mobile.Services;

public interface ICalendarDataService
{
    Task<IReadOnlyList<CalendarEntry>> GetEntriesAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default);

    async Task<CalendarLoadResult> GetLoadResultAsync(DateOnly from, DateOnly to,
        CancellationToken cancellationToken = default) =>
        new(await GetEntriesAsync(from, to, cancellationToken), []);
}

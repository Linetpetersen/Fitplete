using Fitplete.Mobile.Models;

namespace Fitplete.Mobile.Services;

public interface ICalendarDataService
{
    Task<IReadOnlyList<CalendarEntry>> GetEntriesAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default);
}

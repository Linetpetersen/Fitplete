using Fitplete.Domain.Cycle;

namespace Fitplete.Application.Cycle;

public interface ICycleRepository
{
    Task<CycleProfile?> GetProfileAsync(Guid userId, CancellationToken ct);
    Task<MenstrualPeriod?> GetPeriodAsync(Guid userId, Guid id, CancellationToken ct);
    Task<MenstrualPeriod?> GetLatestPeriodOnOrBeforeAsync(Guid userId, DateOnly date, CancellationToken ct);
    Task<IReadOnlyList<MenstrualPeriod>> GetPeriodsAsync(Guid userId, int page, CancellationToken ct);
    Task<IReadOnlyList<MenstrualPeriod>> GetPeriodsInRangeAsync(Guid userId, DateOnly from, DateOnly to, CancellationToken ct);
    Task<DateOnly?> GetLatestStartAsync(Guid userId, CancellationToken ct);
    Task<CycleStatisticsResponse> GetStatisticsAsync(Guid userId, DateOnly today, CancellationToken ct);
    Task<CyclePredictionHistory> GetPredictionHistoryAsync(Guid userId, DateOnly today, CancellationToken ct);
    Task<IReadOnlyList<CycleSymptom>> GetSymptomObservationsAsync(Guid userId, DateOnly currentStart, int cycleDay, CancellationToken ct);
    Task<bool> HasOverlapAsync(Guid userId, DateOnly start, DateOnly? end, Guid? exceptId, CancellationToken ct);
    Task<CycleDay?> GetDayAsync(Guid userId, DateOnly date, CancellationToken ct);
    Task<IReadOnlyList<CycleDay>> GetDaysAsync(Guid userId, DateOnly from, DateOnly to, CancellationToken ct);
    void AddProfile(CycleProfile profile);
    void AddPeriod(MenstrualPeriod period);
    void RemovePeriod(MenstrualPeriod period);
    void AddDay(CycleDay day);
    void RemoveDay(CycleDay day);
    Task SaveAsync(CancellationToken ct);
}

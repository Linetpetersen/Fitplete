using Fitplete.Application.Cycle;
using Fitplete.Domain.Cycle;
using Fitplete.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Fitplete.Infrastructure.Repositories;

public sealed class CycleRepository(FitpleteDbContext context) : ICycleRepository
{
    public Task<CycleProfile?> GetProfileAsync(Guid userId, CancellationToken ct) =>
        context.CycleProfiles.SingleOrDefaultAsync(p => p.UserId == userId, ct);

    public Task<MenstrualPeriod?> GetPeriodAsync(Guid userId, Guid id, CancellationToken ct) =>
        context.MenstrualPeriods.SingleOrDefaultAsync(p => p.UserId == userId && p.Id == id, ct);

    public Task<MenstrualPeriod?> GetLatestPeriodOnOrBeforeAsync(Guid userId, DateOnly date, CancellationToken ct) =>
        context.MenstrualPeriods.AsNoTracking().Where(p => p.UserId == userId && p.StartDate <= date)
            .OrderByDescending(p => p.StartDate).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<MenstrualPeriod>> GetPeriodsAsync(Guid userId, int page, CancellationToken ct) =>
        await context.MenstrualPeriods.AsNoTracking().Where(p => p.UserId == userId)
            .OrderByDescending(p => p.StartDate).ThenBy(p => p.Id).Skip((page - 1) * 25).Take(26).ToListAsync(ct);

    public async Task<IReadOnlyList<MenstrualPeriod>> GetPeriodsInRangeAsync(Guid userId, DateOnly from, DateOnly to, CancellationToken ct) =>
        await context.MenstrualPeriods.AsNoTracking().Where(p => p.UserId == userId && p.StartDate <= to &&
            (!(p.EndDate ?? p.ExpectedEndDate).HasValue || (p.EndDate ?? p.ExpectedEndDate) >= from))
            .OrderBy(p => p.StartDate).ToListAsync(ct);

    public Task<DateOnly?> GetLatestStartAsync(Guid userId, CancellationToken ct) =>
        context.MenstrualPeriods.Where(p => p.UserId == userId).OrderByDescending(p => p.StartDate)
            .Select(p => (DateOnly?)p.StartDate).FirstOrDefaultAsync(ct);

    public async Task<CycleStatisticsResponse> GetStatisticsAsync(Guid userId, DateOnly today, CancellationToken ct)
    {
        // Two recorded starts delimit a cycle, regardless of whether the new bleeding has ended.
        var rows = await context.Database.SqlQuery<CycleStatisticsResponse>($"""
            WITH ResolvedPeriods AS (
                SELECT StartDate, COALESCE(EndDate, CASE WHEN ExpectedEndDate < {today} THEN ExpectedEndDate END) AS EndDate
                FROM MenstrualPeriods WHERE UserId = {userId} AND StartDate <= {today}
            ), OrderedPeriods AS (
                SELECT StartDate, EndDate,
                    LAG(StartDate) OVER (ORDER BY StartDate) AS PreviousStart,
                    LAG(EndDate) OVER (ORDER BY StartDate) AS PreviousEnd
                FROM ResolvedPeriods
            ), FinishedPeriods AS (
                SELECT DATEDIFF(day, StartDate, EndDate) + 1 AS Length
                FROM OrderedPeriods WHERE EndDate IS NOT NULL
            ), FinishedCycles AS (
                SELECT DATEDIFF(day, PreviousStart, StartDate) AS Length
                FROM OrderedPeriods WHERE PreviousStart IS NOT NULL
            )
            SELECT
                (SELECT COUNT(*) FROM FinishedPeriods) AS CompletedPeriodCount,
                (SELECT AVG(CONVERT(float, Length)) FROM FinishedPeriods) AS AveragePeriodLength,
                (SELECT MIN(Length) FROM FinishedPeriods) AS ShortestPeriodLength,
                (SELECT MAX(Length) FROM FinishedPeriods) AS LongestPeriodLength,
                (SELECT COUNT(*) FROM FinishedCycles) AS CompletedCycleCount,
                (SELECT AVG(CONVERT(float, Length)) FROM FinishedCycles) AS AverageCycleLength,
                (SELECT MIN(Length) FROM FinishedCycles) AS ShortestCycleLength,
                (SELECT MAX(Length) FROM FinishedCycles) AS LongestCycleLength
            """).ToListAsync(ct);
        return rows.Single();
    }

    public Task<bool> HasOverlapAsync(Guid userId, DateOnly start, DateOnly? end, Guid? exceptId, CancellationToken ct)
    {
        DateOnly last = end ?? DateOnly.MaxValue;
        return context.MenstrualPeriods.AnyAsync(p => p.UserId == userId && (!exceptId.HasValue || p.Id != exceptId.Value)
            && p.StartDate <= last && (!(p.EndDate ?? p.ExpectedEndDate).HasValue || (p.EndDate ?? p.ExpectedEndDate) >= start), ct);
    }

    public async Task<CyclePredictionHistory> GetPredictionHistoryAsync(Guid userId, DateOnly today, CancellationToken ct)
    {
        var samples = await context.Database.SqlQuery<CyclePredictionSample>($"""
            WITH ResolvedPeriods AS (
                SELECT StartDate, COALESCE(EndDate, CASE WHEN ExpectedEndDate < {today} THEN ExpectedEndDate END) AS EndDate
                FROM MenstrualPeriods WHERE UserId = {userId} AND StartDate <= {today}
            ), OrderedPeriods AS (
                SELECT StartDate, EndDate,
                    LAG(StartDate) OVER (ORDER BY StartDate) AS PreviousStart,
                    LAG(EndDate) OVER (ORDER BY StartDate) AS PreviousEnd
                FROM ResolvedPeriods
            ), RecentCycles AS (
                SELECT TOP ({CyclePredictionCalculator.MaximumSamples}) DATEDIFF(day, PreviousStart, StartDate) AS Length
                FROM OrderedPeriods WHERE PreviousStart IS NOT NULL ORDER BY StartDate DESC
            ), RecentPeriods AS (
                SELECT TOP ({CyclePredictionCalculator.MaximumSamples}) DATEDIFF(day, StartDate, EndDate) + 1 AS Length
                FROM OrderedPeriods WHERE EndDate IS NOT NULL ORDER BY StartDate DESC
            )
            SELECT Length, CAST(1 AS bit) AS IsCycle FROM RecentCycles
            UNION ALL
            SELECT Length, CAST(0 AS bit) AS IsCycle FROM RecentPeriods
            """).ToListAsync(ct);
        return new(samples.Where(s => s.IsCycle).Select(s => s.Length).ToArray(),
            samples.Where(s => !s.IsCycle).Select(s => s.Length).ToArray());
    }

    public Task<CycleDay?> GetDayAsync(Guid userId, DateOnly date, CancellationToken ct) =>
        context.CycleDays.SingleOrDefaultAsync(d => d.UserId == userId && d.Date == date, ct);

    public async Task<IReadOnlyList<CycleSymptom>> GetSymptomObservationsAsync(Guid userId, DateOnly currentStart, int cycleDay, CancellationToken ct)
    {
        // Only intervals bounded by two actual starts are completed cycles. Missing days stay unknown.
        var samples = await context.Database.SqlQuery<CycleSymptomObservation>($"""
            WITH RecentStarts AS (
                SELECT TOP ({CycleSymptomPatterns.MaximumCycles + 1}) StartDate
                FROM MenstrualPeriods WHERE UserId = {userId} AND StartDate <= {currentStart}
                ORDER BY StartDate DESC
            ), Cycles AS (
                SELECT StartDate, LEAD(StartDate) OVER (ORDER BY StartDate) AS NextStart
                FROM RecentStarts
            )
            SELECT d.Symptoms
            FROM Cycles c
            INNER JOIN CycleDays d ON d.UserId = {userId}
                AND d.Date = DATEADD(day, {cycleDay - 1}, c.StartDate)
                AND d.Date < c.NextStart
            WHERE c.NextStart IS NOT NULL
            """).ToListAsync(ct);
        return samples.Select(s => (CycleSymptom)s.Symptoms).ToArray();
    }

    public async Task<IReadOnlyList<CycleDay>> GetDaysAsync(Guid userId, DateOnly from, DateOnly to, CancellationToken ct) =>
        await context.CycleDays.AsNoTracking().Where(d => d.UserId == userId && d.Date >= from && d.Date <= to)
            .OrderBy(d => d.Date).ToListAsync(ct);

    public void AddProfile(CycleProfile profile) => context.CycleProfiles.Add(profile);
    public void AddPeriod(MenstrualPeriod period) => context.MenstrualPeriods.Add(period);
    public void RemovePeriod(MenstrualPeriod period) => context.MenstrualPeriods.Remove(period);
    public void AddDay(CycleDay day) => context.CycleDays.Add(day);
    public void RemoveDay(CycleDay day) => context.CycleDays.Remove(day);

    public async Task SaveAsync(CancellationToken ct)
    {
        try { await context.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new CycleConflictException(); }
        catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 })
        { throw new CycleConflictException(); }
    }
}

internal sealed record CyclePredictionSample(int Length, bool IsCycle);
internal sealed record CycleSymptomObservation(int Symptoms);

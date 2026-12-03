using Fitplete.Domain.Cycle;

namespace Fitplete.Application.Cycle;

internal static class CycleCalendarProjection
{
    public static IReadOnlyList<CycleCalendarResponse> Build(DateOnly from, DateOnly to, DateOnly today,
        CyclePredictionResponse prediction, IReadOnlyList<MenstrualPeriod> periods, MenstrualPeriod? prior,
        MenstrualPeriod? latest, SortedDictionary<DateOnly, CycleCalendarResponse> result)
    {
        var starts = periods.Select(p => p.StartDate).ToList();
        if (prior is not null) starts.Add(prior.StartDate);
        starts = starts.Distinct().Order().ToList();
        int? cycleLength = prediction.EffectiveCycleLength;
        int? periodLength = prediction.EffectivePeriodLength;
        bool canPredict = latest is not null && cycleLength.HasValue && periodLength.HasValue && cycleLength > periodLength;

        for (int number = from.DayNumber; number <= to.DayNumber; number++)
        {
            var date = DateOnly.FromDayNumber(number);
            DateOnly? recordedStart = starts.Where(s => s <= date).Select(s => (DateOnly?)s).LastOrDefault();
            int? cycleDay = recordedStart.HasValue ? number - recordedStart.Value.DayNumber + 1 : null;
            bool estimatedDay = cycleDay.HasValue && date > today;
            result.TryGetValue(date, out var entry);

            if (canPredict && date >= today && date > latest!.StartDate)
            {
                int elapsed = number - latest.StartDate.DayNumber;
                int interval = cycleLength!.Value;
                int offset = elapsed % interval;
                int predictedStart = number - offset;
                // A recorded period always takes priority, including an actual late end.
                if (elapsed >= interval && predictedStart > latest.EffectiveEnd(today).DayNumber)
                {
                    if (date > today) { cycleDay = offset + 1; estimatedDay = true; }
                    if (offset < periodLength && entry?.Menstruation != true)
                        entry = (entry ?? Empty(date)) with { Menstruation = true, IsEstimate = true };
                }
            }

            if (entry is not null || cycleDay.HasValue)
                result[date] = (entry ?? Empty(date)) with { CycleDay = cycleDay, IsCycleDayEstimated = estimatedDay };
        }
        return result.Values.ToList();
    }

    private static CycleCalendarResponse Empty(DateOnly date) => new(date, false, false, CycleSymptom.None, null);
}

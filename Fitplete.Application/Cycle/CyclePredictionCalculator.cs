using Fitplete.Domain.Cycle;

namespace Fitplete.Application.Cycle;

public static class CyclePredictionCalculator
{
    public const int MinimumSamples = 3;
    public const int MaximumSamples = 6;

    public static CyclePredictionResponse Calculate(CycleProfile? profile, CyclePredictionHistory history)
    {
        var cycles = history.CycleLengths.Take(MaximumSamples).ToArray();
        var periods = history.PeriodLengths.Take(MaximumSamples).ToArray();
        int? suggestedCycle = Median(cycles), suggestedPeriod = Median(periods);
        bool configured = ValidPair(profile?.TypicalCycleLength, profile?.TypicalPeriodLength);
        bool available = cycles.Length >= MinimumSamples && periods.Length >= MinimumSamples && ValidPair(suggestedCycle, suggestedPeriod);
        bool active = configured && available && profile?.UseAutomaticPrediction == true;
        return new(profile?.UseAutomaticPrediction ?? false, available, active, configured,
            configured ? active ? suggestedCycle : profile!.TypicalCycleLength : null,
            configured ? active ? suggestedPeriod : profile!.TypicalPeriodLength : null,
            cycles.Length, periods.Length, suggestedCycle, suggestedPeriod);
    }

    private static bool ValidPair(int? cycle, int? period) => cycle is >= 1 and <= 365 && period is >= 1 and <= 30 && cycle > period;

    private static int? Median(int[] values)
    {
        if (values.Length == 0) return null;
        var sorted = values.Order().ToArray();
        int middle = sorted.Length / 2;
        double median = sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + (double)sorted[middle]) / 2;
        return (int)Math.Round(median, MidpointRounding.AwayFromZero);
    }
}

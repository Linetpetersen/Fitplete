using Fitplete.Domain.Cycle;

namespace Fitplete.Application.Cycle;

public static class CycleSymptomPatterns
{
    public const int MaximumCycles = 6;
    public const int MinimumOccurrences = 3;

    public static IReadOnlyList<CycleSymptomPatternResponse> Find(IReadOnlyList<CycleSymptom> observations) =>
        Enum.GetValues<CycleSymptom>().Where(s => s != CycleSymptom.None)
            .Select(symptom => new CycleSymptomPatternResponse(symptom, observations.Count(day => day.HasFlag(symptom))))
            .Where(pattern => pattern.Occurrences >= MinimumOccurrences && pattern.Occurrences * 2 >= observations.Count)
            .OrderByDescending(pattern => pattern.Occurrences).ThenBy(pattern => pattern.Symptom).ToArray();
}

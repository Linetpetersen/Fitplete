using Fitplete.Domain.Cycle;

namespace Fitplete.Application.Cycle;

public sealed record SaveCycleSettingsRequest(int? TypicalCycleLength, int? Revision, int? TypicalPeriodLength = null, bool UseAutomaticPrediction = false);
public sealed record StartPeriodRequest(DateOnly StartDate, int? Revision, Guid? ReplacePeriodId = null);
public sealed record StopPeriodRequest(DateOnly StopDate, int? Revision);
public sealed record SavePeriodRequest(DateOnly StartDate, DateOnly? EndDate, int? Revision);
public sealed record SaveCycleDayRequest(CycleSymptom Symptoms, CycleMood? Mood, int? Revision,
    IReadOnlyList<CycleMood>? Moods = null,
    CycleBleeding? Bleeding = null, string? Note = null);
public sealed record CycleMutationResponse(int Revision, Guid? PeriodId = null);
public sealed record PeriodResponse(Guid Id, DateOnly StartDate, DateOnly? EndDate, DateOnly? ExpectedEndDate = null, bool IsAutomaticallyEnded = false);
public sealed record PeriodEditResponse(PeriodResponse Period, int Revision);
public sealed record PeriodPageResponse(IReadOnlyList<PeriodResponse> Items, int Page, bool HasMore);
public sealed record CycleOverviewResponse(int Revision, int? TypicalCycleLength, DateOnly? NextPeriodDate,
    DateOnly Date, PeriodResponse? Period, CycleSymptom Symptoms, CycleMood? Mood, DateOnly Today, int? TypicalPeriodLength = null,
    PeriodResponse? StoppablePeriod = null, IReadOnlyList<CycleMood>? Moods = null,
    CycleBleeding? Bleeding = null, string? Note = null, CyclePredictionResponse? Prediction = null);
public sealed record CycleCalendarResponse(DateOnly Date, bool Menstruation, bool IsEstimate,
    CycleSymptom Symptoms, CycleMood? Mood, bool IsProjectedPeriod = false,
    IReadOnlyList<CycleMood>? Moods = null,
    CycleBleeding? Bleeding = null, bool HasNote = false, int? CycleDay = null, bool IsCycleDayEstimated = false);

public sealed record CycleStatisticsResponse(int CompletedPeriodCount, double? AveragePeriodLength,
    int? ShortestPeriodLength, int? LongestPeriodLength, int CompletedCycleCount,
    double? AverageCycleLength, int? ShortestCycleLength, int? LongestCycleLength);

public sealed record CyclePredictionHistory(IReadOnlyList<int> CycleLengths, IReadOnlyList<int> PeriodLengths);
public sealed record CyclePredictionResponse(bool UseAutomaticPrediction, bool CanUseAutomaticPrediction,
    bool IsAutomaticPredictionActive, bool HasRequiredSettings, int? EffectiveCycleLength, int? EffectivePeriodLength,
    int CycleSampleCount, int PeriodSampleCount, int? SuggestedCycleLength, int? SuggestedPeriodLength);

public sealed record CycleSymptomPatternResponse(CycleSymptom Symptom, int Occurrences);
public sealed record CycleSymptomOutlookResponse(DateOnly Date, int? CycleDay, int ObservedCycleCount,
    IReadOnlyList<CycleSymptomPatternResponse> Patterns);

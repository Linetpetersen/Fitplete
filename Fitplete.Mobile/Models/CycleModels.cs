using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace Fitplete.Mobile.Models;

[Flags]
public enum CycleSymptomOption { None = 0, Cramps = 1, Headache = 2, Bloating = 4, Tiredness = 8, TenderBreasts = 16, BackPain = 32, Acne = 64, Nausea = 128, Diarrhea = 256, Constipation = 512, FoodCravings = 1024, SleepProblems = 2048, HotFlashes = 4096, Dizziness = 8192 }
public enum CycleMoodOption { Neutral = 1, Happy = 2, Sad = 3, Irritable = 4, Anxious = 5, Calm = 6, Energetic = 7, Sensitive = 8, Stressed = 9, Tearful = 10, Unmotivated = 11, MoodSwings = 12 }
public enum CycleBleedingOption { Spotting = 1, Light = 2, Medium = 3, Heavy = 4 }
public sealed record CycleSymptomPatternItem(CycleSymptomOption Symptom, int Occurrences);
public sealed record CycleSymptomOutlookItem(DateOnly Date, int? CycleDay, int ObservedCycleCount,
    IReadOnlyList<CycleSymptomPatternItem> Patterns);
public sealed record CyclePeriodItem(Guid Id, DateOnly StartDate, DateOnly? EndDate, DateOnly? ExpectedEndDate = null, bool IsAutomaticallyEnded = false);
public sealed record CyclePeriodEditItem(CyclePeriodItem Period, int Revision);
public sealed record CyclePeriodPage(IReadOnlyList<CyclePeriodItem> Items, int Page, bool HasMore);
public sealed record CycleOverviewItem(int Revision, int? TypicalCycleLength, DateOnly? NextPeriodDate,
    DateOnly Date, CyclePeriodItem? Period, CycleSymptomOption Symptoms, CycleMoodOption? Mood, DateOnly Today, int? TypicalPeriodLength = null,
    CyclePeriodItem? StoppablePeriod = null, IReadOnlyList<CycleMoodOption>? Moods = null,
    CycleBleedingOption? Bleeding = null, string? Note = null, CyclePredictionItem? Prediction = null);
public sealed record CycleCalendarItem(DateOnly Date, bool Menstruation, bool IsEstimate, CycleSymptomOption Symptoms, CycleMoodOption? Mood, bool IsProjectedPeriod = false,
    IReadOnlyList<CycleMoodOption>? Moods = null,
    CycleBleedingOption? Bleeding = null, bool HasNote = false, int? CycleDay = null, bool IsCycleDayEstimated = false);
public sealed record CycleStatisticsItem(int CompletedPeriodCount, double? AveragePeriodLength,
    int? ShortestPeriodLength, int? LongestPeriodLength, int CompletedCycleCount,
    double? AverageCycleLength, int? ShortestCycleLength, int? LongestCycleLength);
public sealed record CycleSaveResult(int Revision, Guid? PeriodId);
public sealed record SaveCycleSettings(int? TypicalCycleLength, int Revision, int? TypicalPeriodLength = null, bool UseAutomaticPrediction = false);
public sealed record CyclePredictionItem(bool UseAutomaticPrediction, bool CanUseAutomaticPrediction,
    bool IsAutomaticPredictionActive, bool HasRequiredSettings, int? EffectiveCycleLength, int? EffectivePeriodLength,
    int CycleSampleCount, int PeriodSampleCount, int? SuggestedCycleLength, int? SuggestedPeriodLength);
public sealed record StartCyclePeriod(DateOnly StartDate, int Revision, Guid? ReplacePeriodId = null);
public sealed record StopCyclePeriod(DateOnly StopDate, int Revision);
public sealed record SaveCyclePeriod(DateOnly StartDate, DateOnly? EndDate, int Revision);
public sealed record SaveCycleDay(CycleSymptomOption Symptoms, CycleMoodOption? Mood, int Revision,
    IReadOnlyList<CycleMoodOption>? Moods = null,
    CycleBleedingOption? Bleeding = null, string? Note = null);

public sealed class CycleSettingsForm : IValidatableObject
{
    [System.ComponentModel.DataAnnotations.RangeAttribute(1, 365, ErrorMessage = "Angiv mellem 1 og 365 cyklusdage.")]
    [System.ComponentModel.DataAnnotations.RequiredAttribute(ErrorMessage = "Angiv cykluslængden i dage.")]
    public int? TypicalCycleLength { get; set; }

    [System.ComponentModel.DataAnnotations.RangeAttribute(1, 30, ErrorMessage = "Angiv mellem 1 og 30 menstruationsdage.")]
    [System.ComponentModel.DataAnnotations.RequiredAttribute(ErrorMessage = "Angiv menstruationslængden i dage.")]
    public int? TypicalPeriodLength { get; set; }
    public bool UseAutomaticPrediction { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (TypicalCycleLength.HasValue && TypicalPeriodLength.HasValue && TypicalCycleLength <= TypicalPeriodLength)
            yield return new ValidationResult("Cykluslængden skal være længere end menstruationslængden.", [nameof(TypicalCycleLength)]);
    }
}

public sealed class CyclePeriodForm
{
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
}

public static class CycleLabels
{
    public static readonly CultureInfo Danish = new("da-DK");
    public static string Date(DateOnly value) => value.ToString("d. MMMM yyyy", Danish);
    public static string Iso(DateOnly value) => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    public static DateOnly ParseDate(string? value) => DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture,
        DateTimeStyles.None, out var date) && date != default ? date : DateOnly.FromDateTime(DateTime.Today);
    public static string Symptom(CycleSymptomOption value) => value switch
    {
        CycleSymptomOption.Cramps => "Kramper", CycleSymptomOption.Headache => "Hovedpine",
        CycleSymptomOption.Bloating => "Oppustethed", CycleSymptomOption.Tiredness => "Træthed",
        CycleSymptomOption.TenderBreasts => "Ømme bryster", CycleSymptomOption.BackPain => "Rygsmerter",
        CycleSymptomOption.Acne => "Akne", CycleSymptomOption.Nausea => "Kvalme",
        CycleSymptomOption.Diarrhea => "Diarré", CycleSymptomOption.Constipation => "Forstoppelse",
        CycleSymptomOption.FoodCravings => "Madtrang", CycleSymptomOption.SleepProblems => "Søvnproblemer",
        CycleSymptomOption.HotFlashes => "Hedeture", CycleSymptomOption.Dizziness => "Svimmelhed", _ => ""
    };
    public static string Mood(CycleMoodOption value) => value switch
    {
        CycleMoodOption.Neutral => "Neutralt", CycleMoodOption.Happy => "Glad", CycleMoodOption.Sad => "Trist",
        CycleMoodOption.Irritable => "Irritabel", CycleMoodOption.Anxious => "Urolig", CycleMoodOption.Calm => "Rolig",
        CycleMoodOption.Energetic => "Energisk", CycleMoodOption.Sensitive => "Følsom",
        CycleMoodOption.Stressed => "Stresset", CycleMoodOption.Tearful => "Grådlabil",
        CycleMoodOption.Unmotivated => "Umotiveret", CycleMoodOption.MoodSwings => "Humørsvingninger", _ => ""
    };
    public static string Bleeding(CycleBleedingOption value) => value switch
    {
        CycleBleedingOption.Spotting => "Pletblødning", CycleBleedingOption.Light => "Let",
        CycleBleedingOption.Medium => "Middel", CycleBleedingOption.Heavy => "Kraftig", _ => ""
    };
    public static string DaySummary(CycleSymptomOption symptoms, CycleMoodOption? mood,
        IReadOnlyList<CycleMoodOption>? moods = null,
        CycleBleedingOption? bleeding = null, bool hasNote = false)
    {
        var labels = new List<string>();
        if (bleeding.HasValue) labels.Add($"Blødning: {Bleeding(bleeding.Value)}");
        labels.AddRange(Enum.GetValues<CycleSymptomOption>().Where(s => s != CycleSymptomOption.None && symptoms.HasFlag(s))
            .Select(Symptom));
        var selectedMoods = moods ?? (mood.HasValue ? [mood.Value] : Array.Empty<CycleMoodOption>());
        if (selectedMoods.Count > 0) labels.Add($"Humør: {string.Join(", ", selectedMoods.Select(Mood))}");
        if (hasNote) labels.Add("Dagsnote");
        return string.Join(" · ", labels);
    }
}

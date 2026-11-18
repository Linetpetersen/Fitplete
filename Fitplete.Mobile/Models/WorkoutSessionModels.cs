using System.Globalization;

namespace Fitplete.Mobile.Models;

public enum WorkoutSessionState
{
    InProgress = 1,
    Completed = 2
}

public enum WorkoutSetKind
{
    Normal = 1,
    Warmup = 2,
    Drop = 3,
    Failure = 4,
    Superset = 5
}

public sealed class WorkoutSessionItem
{
    public Guid Id { get; set; }
    public Guid? WorkoutTemplateId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateOnly WorkoutDate { get; set; }
    public WorkoutSessionState Status { get; set; }
    public int Revision { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public DateTime? RestEndsAtUtc { get; set; }
    public Guid? RestExerciseId { get; set; }
    public int CompletedSetCount { get; set; }
    public decimal TotalVolumeKg { get; set; }
    public int? DurationSeconds { get; set; }
    public List<WorkoutSessionExerciseItem> Exercises { get; set; } = [];
}

public sealed class WorkoutSessionExerciseItem
{
    public Guid Id { get; set; }
    public Guid ExerciseId { get; set; }
    public string ExerciseName { get; set; } = string.Empty;
    public MuscleGroupOption MuscleGroup { get; set; }
    public EquipmentOption Equipment { get; set; }
    public string? Notes { get; set; }
    public int Position { get; set; }
    public int? SupersetGroup { get; set; }
    public int RestSeconds { get; set; } = 120;
    public List<WorkoutSessionSetItem> Sets { get; set; } = [];
}

public sealed class WorkoutSessionSetItem
{
    public Guid Id { get; set; }
    public int Position { get; set; }
    public int? Repetitions { get; set; }
    public decimal? WeightKg { get; set; }
    public WorkoutSetKind SetType { get; set; }
    public bool IsCompleted { get; set; }
}

public sealed class WorkoutCalendarEntryItem
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateOnly WorkoutDate { get; set; }
    public WorkoutSessionState Status { get; set; }
    public int CompletedSetCount { get; set; }
}

public sealed class WorkoutSessionSummary
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateOnly WorkoutDate { get; set; }
    public DateTime CompletedAtUtc { get; set; }
    public int ExerciseCount { get; set; }
    public int CompletedSetCount { get; set; }
    public int? DurationSeconds { get; set; }
}

public sealed class WorkoutSessionForm
{
    public string Title { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateOnly WorkoutDate { get; set; }
    public List<WorkoutSessionExerciseForm> Exercises { get; set; } = [];
}

public sealed class WorkoutSessionExerciseForm
{
    public Guid ExerciseId { get; set; }
    public string Name { get; set; } = string.Empty;
    public MuscleGroupOption MuscleGroup { get; set; }
    public EquipmentOption Equipment { get; set; }
    public string? Notes { get; set; }
    public int? SupersetGroup { get; set; }
    public int RestSeconds { get; set; } = 120;
    public List<WorkoutSessionSetForm> Sets { get; set; } = [];
}

public sealed class WorkoutSessionSetForm
{
    public string RepetitionsText { get; set; } = string.Empty;
    public string WeightText { get; set; } = string.Empty;
    public int? Repetitions
    {
        get => int.TryParse(RepetitionsText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : null;
        set => RepetitionsText = value?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
    }
    public decimal? WeightKg
    {
        get => ParseDecimal(WeightText);
        set => WeightText = value?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
    }
    private static decimal? ParseDecimal(string text) => decimal.TryParse(text,
        NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture,
        out decimal value) ? value : null;
    public bool IsValid =>
        (string.IsNullOrWhiteSpace(RepetitionsText) ? !IsCompleted : Repetitions is >= 1 and <= 1000) &&
        (string.IsNullOrWhiteSpace(WeightText) || (WeightKg is decimal weight && weight is >= 0m and <= 2000m && decimal.Round(weight, 2) == weight)) &&
        Enum.IsDefined(SetType);
    public WorkoutSetKind SetType { get; set; } = WorkoutSetKind.Normal;
    public bool IsCompleted { get; set; }
}

public sealed record StartWorkoutSessionRequest(Guid? TemplateId, DateOnly WorkoutDate, string? Title);

public sealed record SaveWorkoutSessionSetRequest(
    int? Repetitions, decimal? WeightKg, WorkoutSetKind SetType, bool IsCompleted);

public sealed record SaveWorkoutSessionExerciseRequest(
    Guid ExerciseId, string? Notes, IReadOnlyList<SaveWorkoutSessionSetRequest> Sets,
    int? SupersetGroup = null, int RestSeconds = 120);

public sealed record SaveWorkoutSessionRequest(
    int Revision, string Title, string? Notes, DateOnly WorkoutDate,
    DateTime? RestEndsAtUtc, IReadOnlyList<SaveWorkoutSessionExerciseRequest> Exercises,
    Guid? RestExerciseId = null);

public sealed record FinishWorkoutSessionRequest(int Revision, bool UpdateTemplate = false);

public sealed record RepeatWorkoutSessionRequest(DateOnly WorkoutDate);

public sealed class WorkoutHistoryPage
{
    public List<WorkoutSessionSummary> Items { get; set; } = [];
    public int Page { get; set; }
    public bool HasMore { get; set; }
}

public sealed class WorkoutTrainingProfile
{
    public int TotalWorkouts { get; set; }
    public List<WorkoutSessionItem> Items { get; set; } = [];
    public int Page { get; set; }
    public bool HasMore { get; set; }
}

public sealed class WorkoutPreviousSetItem
{
    public int Position { get; set; }
    public int? Repetitions { get; set; }
    public decimal? WeightKg { get; set; }
    public WorkoutSetKind SetType { get; set; }
}

public sealed class WorkoutPreviousExerciseItem
{
    public DateOnly WorkoutDate { get; set; }
    public string WorkoutTitle { get; set; } = string.Empty;
    public List<WorkoutPreviousSetItem> Sets { get; set; } = [];
}

public sealed class WorkoutExerciseProgressItem
{
    public Guid ExerciseId { get; set; }
    public WorkoutPreviousExerciseItem? Previous { get; set; }
    public decimal? BestWeightKg { get; set; }
    public decimal? BestEstimatedOneRepMaxKg { get; set; }
}

public static class WorkoutProgress
{
    public static bool HasNewRecord(WorkoutSessionExerciseForm exercise, WorkoutExerciseProgressItem progress) =>
        exercise.Sets.Any(set => set.IsValid && set.IsCompleted && set.WeightKg.HasValue &&
            set.Repetitions.HasValue && set.SetType is WorkoutSetKind.Normal or WorkoutSetKind.Failure &&
            ((!progress.BestWeightKg.HasValue || set.WeightKg.Value > progress.BestWeightKg.Value) ||
             (set.Repetitions.Value <= 12 && (!progress.BestEstimatedOneRepMaxKg.HasValue ||
                decimal.Round(set.WeightKg.Value * (1m + set.Repetitions.Value / 30m), 1) >
                    progress.BestEstimatedOneRepMaxKg.Value))));
}

public static class WorkoutDuration
{
    public static string Format(int seconds)
    {
        TimeSpan elapsed = TimeSpan.FromSeconds(Math.Max(0, seconds));
        return $"{(int)elapsed.TotalHours}:{elapsed.Minutes:00}";
    }
}


public static class WorkoutRest
{
    public static int? AfterCompletedSet(IReadOnlyList<WorkoutSessionExerciseForm> exercises,
        WorkoutSessionExerciseForm exercise, WorkoutSessionSetForm set)
    {
        int round = exercise.Sets.IndexOf(set);
        if (!set.IsCompleted || round < 0) return null;
        if (!exercise.SupersetGroup.HasValue)
            return round < exercise.Sets.Count - 1 ? exercise.RestSeconds : null;

        List<WorkoutSessionExerciseForm> members = exercises
            .Where(item => item.SupersetGroup == exercise.SupersetGroup).ToList();
        if (members.Count < 2 || !members.Any(item => item.Sets.Count > round + 1) ||
            members.Where(item => item.Sets.Count > round).Any(item => !item.Sets[round].IsCompleted))
            return null;

        return members.Max(item => item.RestSeconds);
    }
}

public static class WorkoutStartTime
{
    public static DateTime InDenmark(DateTime utc)
    {
        TimeZoneInfo timezone;
        try { timezone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen"); }
        catch (TimeZoneNotFoundException) { timezone = TimeZoneInfo.FindSystemTimeZoneById("Romance Standard Time"); }
        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), timezone);
    }
}

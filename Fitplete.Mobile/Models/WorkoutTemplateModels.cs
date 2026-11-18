using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace Fitplete.Mobile.Models;

public sealed class WorkoutTemplatePage
{
    public List<WorkoutTemplateSummary> Items { get; set; } = [];
    public int Page { get; set; }
    public bool HasMore { get; set; }
}

public sealed class WorkoutTemplateSummary
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int ExerciseCount { get; set; }
    public int SetCount { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public int Revision { get; set; }
}

public sealed class WorkoutTemplateItem
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public int Revision { get; set; }
    public List<WorkoutTemplateExerciseItem> Exercises { get; set; } = [];
}

public sealed class WorkoutTemplateExerciseItem
{
    public Guid Id { get; set; }
    public Guid ExerciseId { get; set; }
    public string ExerciseName { get; set; } = string.Empty;
    public MuscleGroupOption MuscleGroup { get; set; }
    public EquipmentOption Equipment { get; set; }
    public int Position { get; set; }
    public int? SupersetGroup { get; set; }
    public int RestSeconds { get; set; } = 120;
    public List<WorkoutTemplateSetItem> Sets { get; set; } = [];
}

public sealed class WorkoutTemplateSetItem
{
    public Guid Id { get; set; }
    public int Position { get; set; }
    public int TargetRepetitions { get; set; }
    public decimal? TargetWeightKg { get; set; }
    public WorkoutSetKind SetType { get; set; } = WorkoutSetKind.Normal;
}

public sealed class WorkoutTemplateForm
{
    [Required(ErrorMessage = "Angiv en titel.")]
    [StringLength(150, ErrorMessage = "Titlen må højst være 150 tegn.")]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Noter må højst være 1000 tegn.")]
    public string? Notes { get; set; }

    public List<WorkoutTemplateExerciseForm> Exercises { get; set; } = [];
}

public sealed class WorkoutTemplateExerciseForm
{
    public Guid ExerciseId { get; set; }
    public string Name { get; set; } = string.Empty;
    public MuscleGroupOption MuscleGroup { get; set; }
    public EquipmentOption Equipment { get; set; }
    public int? SupersetGroup { get; set; }
    public int RestSeconds { get; set; } = 120;
    public List<WorkoutTemplateSetForm> Sets { get; set; } = [];
}

public sealed class WorkoutTemplateSetForm
{
    public WorkoutSetKind SetType { get; set; } = WorkoutSetKind.Normal;
    public string RepetitionsText { get; set; } = "10";
    public string WeightText { get; set; } = string.Empty;

    public int TargetRepetitions
    {
        get => int.TryParse(RepetitionsText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : 0;
        set => RepetitionsText = value.ToString(CultureInfo.InvariantCulture);
    }

    public decimal? TargetWeightKg
    {
        get => decimal.TryParse(WeightText, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture, out decimal value) ? value : null;
        set => WeightText = value?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
    }

    public bool IsValid => Enum.IsDefined(SetType) && TargetRepetitions is >= 1 and <= 1000 &&
        (string.IsNullOrWhiteSpace(WeightText) ||
            (TargetWeightKg is decimal weight && weight is >= 0m and <= 2000m && decimal.Round(weight, 2) == weight));
}

public sealed record SaveWorkoutTemplateRequest(
    string Title,
    string? Notes,
    IReadOnlyList<SaveWorkoutTemplateExerciseRequest> Exercises,
    int? Revision = null);

public sealed record SaveWorkoutTemplateExerciseRequest(
    Guid ExerciseId,
    IReadOnlyList<SaveWorkoutTemplateSetRequest> Sets,
    int? SupersetGroup = null, int RestSeconds = 120);

public sealed record SaveWorkoutTemplateSetRequest(int TargetRepetitions, decimal? TargetWeightKg, WorkoutSetKind SetType = WorkoutSetKind.Normal);

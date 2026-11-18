namespace Fitplete.Domain.Training;

public sealed class WorkoutTemplateSet
{
    public Guid Id { get; private set; }
    public Guid WorkoutTemplateExerciseId { get; private set; }
    public int Position { get; private set; }
    public int TargetRepetitions { get; private set; }
    public decimal? TargetWeightKg { get; private set; }

    public WorkoutSetType SetType { get; private set; } = WorkoutSetType.Normal;

    private WorkoutTemplateSet()
    {
    }

    public WorkoutTemplateSet(Guid exerciseId, int position, int repetitions, decimal? weightKg, WorkoutSetType setType = WorkoutSetType.Normal)
    {
        if (exerciseId == Guid.Empty || position < 0)
        {
            throw new ArgumentException("A valid template exercise and position are required.");
        }

        if (repetitions is < 1 or > 1000)
        {
            throw new ArgumentOutOfRangeException(nameof(repetitions));
        }

        if (weightKg is < 0m or > 2000m ||
            (weightKg.HasValue && decimal.Round(weightKg.Value, 2) != weightKg.Value))
        {
            throw new ArgumentOutOfRangeException(nameof(weightKg));
        }

        if (!Enum.IsDefined(setType))
        {
            throw new ArgumentOutOfRangeException(nameof(setType));
        }

        SetType = setType;
        Id = Guid.NewGuid();
        WorkoutTemplateExerciseId = exerciseId;
        Position = position;
        TargetRepetitions = repetitions;
        TargetWeightKg = weightKg;
    }
}

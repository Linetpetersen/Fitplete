namespace Fitplete.Domain.Training;

public sealed class WorkoutSessionSet
{
    public Guid Id { get; private set; }
    public Guid WorkoutSessionExerciseId { get; private set; }
    public int Position { get; private set; }
    public int? Repetitions { get; private set; }
    public decimal? WeightKg { get; private set; }
    // Retained for existing database rows; new input and API contracts omit RPE.
    public decimal? Rpe { get; private set; }
    public WorkoutSetType SetType { get; private set; }
    public bool IsCompleted { get; private set; }

    private WorkoutSessionSet()
    {
    }

    public WorkoutSessionSet(Guid exerciseId, int position, WorkoutSessionSetInput input)
    {
        if (exerciseId == Guid.Empty)
        {
            throw new ArgumentException("An exercise is required.", nameof(exerciseId));
        }

        Id = Guid.NewGuid();
        WorkoutSessionExerciseId = exerciseId;
        Update(position, input);
    }

    public void Update(int position, WorkoutSessionSetInput input)
    {
        if (position < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(position));
        }

        Validate(input);
        Position = position;
        Repetitions = input.Repetitions;
        WeightKg = input.WeightKg;
        SetType = input.SetType;
        IsCompleted = input.IsCompleted;
    }

    public static void Validate(WorkoutSessionSetInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.Repetitions is < 1 or > 1000 || input.WeightKg is < 0m or > 2000m ||
            (input.WeightKg.HasValue && decimal.Round(input.WeightKg.Value, 2) != input.WeightKg.Value) ||
            !Enum.IsDefined(input.SetType))
        {
            throw new ArgumentException("Workout set has invalid repetitions, weight or type.", nameof(input));
        }

        if (input.IsCompleted && !input.Repetitions.HasValue)
        {
            throw new ArgumentException("Completed sets must have repetitions.", nameof(input));
        }
    }
}

namespace Fitplete.Domain.Training;

public sealed class WorkoutSessionExercise
{
    private readonly List<WorkoutSessionSet> _sets = [];

    public Guid Id { get; private set; }
    public Guid WorkoutSessionId { get; private set; }
    public Guid ExerciseId { get; private set; }
    public string ExerciseNameSnapshot { get; private set; } = string.Empty;
    public MuscleGroup MuscleGroupSnapshot { get; private set; }
    public EquipmentType EquipmentSnapshot { get; private set; }
    public string? Notes { get; private set; }
    public int Position { get; private set; }
    public int? SupersetGroup { get; private set; }
    public int RestSeconds { get; private set; } = WorkoutRestDuration.DefaultSeconds;
    public IReadOnlyCollection<WorkoutSessionSet> Sets => _sets.AsReadOnly();

    private WorkoutSessionExercise()
    {
    }

    public WorkoutSessionExercise(Guid sessionId, int position, WorkoutSessionExerciseInput input)
    {
        if (sessionId == Guid.Empty || position < 0)
        {
            throw new ArgumentException("A valid session and position are required.");
        }

        ArgumentNullException.ThrowIfNull(input);
        if (input.ExerciseId == Guid.Empty || string.IsNullOrWhiteSpace(input.ExerciseName) ||
            input.ExerciseName.Trim().Length > 150 || !Enum.IsDefined(input.MuscleGroup) ||
            !Enum.IsDefined(input.Equipment))
        {
            throw new ArgumentException("Exercise snapshot is invalid.", nameof(input));
        }

        Id = Guid.NewGuid();
        WorkoutSessionId = sessionId;
        ExerciseId = input.ExerciseId;
        ExerciseNameSnapshot = input.ExerciseName.Trim();
        MuscleGroupSnapshot = input.MuscleGroup;
        EquipmentSnapshot = input.Equipment;
        Update(position, input.Notes, input.Sets, input.SupersetGroup, input.RestSeconds);
    }

    public static void ValidateInput(WorkoutSessionExerciseInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.ExerciseId == Guid.Empty || string.IsNullOrWhiteSpace(input.ExerciseName) ||
            input.ExerciseName.Trim().Length > 150 || !Enum.IsDefined(input.MuscleGroup) ||
            !Enum.IsDefined(input.Equipment) || (input.Notes is not null && input.Notes.Trim().Length > 1000) ||
            input.Sets is null || input.Sets.Count is < 1 or > 20)
            throw new ArgumentException("Exercise snapshot or sets are invalid.", nameof(input));
        if (!WorkoutRestDuration.IsValid(input.RestSeconds))
        {
            throw new ArgumentOutOfRangeException(nameof(input.RestSeconds));
        }

        foreach (WorkoutSessionSetInput set in input.Sets) WorkoutSessionSet.Validate(set);
    }

    public void Update(int position, string? notes, IReadOnlyList<WorkoutSessionSetInput> sets, int? supersetGroup = null, int restSeconds = WorkoutRestDuration.DefaultSeconds)
    {
        if (position < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(position));
        }

        if (notes is not null && notes.Trim().Length > 1000)
        {
            throw new ArgumentException("Exercise notes must not exceed 1000 characters.", nameof(notes));
        }

        ArgumentNullException.ThrowIfNull(sets);
        if (sets.Count is < 1 or > 20)
        {
            throw new ArgumentException("An exercise must have 1 to 20 sets.", nameof(sets));
        }

        for (int index = 0; index < sets.Count; index++)
        {
            WorkoutSessionSet.Validate(sets[index]);
        }

        if (supersetGroup is < 1 or > 10)
        {
            throw new ArgumentOutOfRangeException(nameof(supersetGroup));
        }

        if (!WorkoutRestDuration.IsValid(restSeconds))
        {
            throw new ArgumentOutOfRangeException(nameof(restSeconds));
        }

        Position = position;
        SupersetGroup = supersetGroup;
        RestSeconds = restSeconds;
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        List<WorkoutSessionSet> ordered = _sets.OrderBy(set => set.Position).ToList();
        List<WorkoutSessionSet> replacement = new(sets.Count);
        for (int index = 0; index < sets.Count; index++)
        {
            if (index < ordered.Count)
            {
                ordered[index].Update(index, sets[index]);
                replacement.Add(ordered[index]);
            }
            else
            {
                replacement.Add(new WorkoutSessionSet(Id, index, sets[index]));
            }
        }

        _sets.Clear();
        _sets.AddRange(replacement);
    }
}

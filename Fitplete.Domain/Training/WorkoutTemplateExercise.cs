namespace Fitplete.Domain.Training;

public sealed class WorkoutTemplateExercise
{
    private readonly List<WorkoutTemplateSet> _sets = [];

    public Guid Id { get; private set; }
    public Guid WorkoutTemplateId { get; private set; }
    public Guid ExerciseId { get; private set; }
    public string ExerciseNameSnapshot { get; private set; } = string.Empty;
    public MuscleGroup MuscleGroupSnapshot { get; private set; }
    public EquipmentType EquipmentSnapshot { get; private set; }
    public int Position { get; private set; }
    public int? SupersetGroup { get; private set; }
    public int RestSeconds { get; private set; } = WorkoutRestDuration.DefaultSeconds;
    public IReadOnlyCollection<WorkoutTemplateSet> Sets => _sets.AsReadOnly();

    private WorkoutTemplateExercise()
    {
    }

    public WorkoutTemplateExercise(
        Guid workoutTemplateId,
        Guid exerciseId,
        string exerciseName,
        MuscleGroup muscleGroup,
        EquipmentType equipment,
        int position,
        IReadOnlyList<(int Repetitions, decimal? WeightKg)> sets,
        int? supersetGroup = null,
        int restSeconds = WorkoutRestDuration.DefaultSeconds)
        : this(workoutTemplateId, exerciseId, exerciseName, muscleGroup, equipment, position,
            sets?.Select(set => (set.Repetitions, set.WeightKg, WorkoutSetType.Normal)).ToList()
                ?? throw new ArgumentNullException(nameof(sets)), supersetGroup, restSeconds)
    {
    }

    public WorkoutTemplateExercise(
        Guid workoutTemplateId,
        Guid exerciseId,
        string exerciseName,
        MuscleGroup muscleGroup,
        EquipmentType equipment,
        int position,
        IReadOnlyList<(int Repetitions, decimal? WeightKg, WorkoutSetType SetType)> sets,
        int? supersetGroup = null,
        int restSeconds = WorkoutRestDuration.DefaultSeconds)
    {
        if (workoutTemplateId == Guid.Empty || exerciseId == Guid.Empty)
        {
            throw new ArgumentException("Template and exercise IDs are required.");
        }

        if (string.IsNullOrWhiteSpace(exerciseName) || exerciseName.Trim().Length > 150)
        {
            throw new ArgumentException("Exercise name snapshot is invalid.", nameof(exerciseName));
        }

        if (!Enum.IsDefined(muscleGroup) || !Enum.IsDefined(equipment) || position < 0)
        {
            throw new ArgumentException("Exercise snapshot or position is invalid.");
        }

        ArgumentNullException.ThrowIfNull(sets);
        if (sets.Count is < 1 or > 20)
        {
            throw new ArgumentException("An exercise must have 1 to 20 planned sets.", nameof(sets));
        }

        Id = Guid.NewGuid();
        WorkoutTemplateId = workoutTemplateId;
        ExerciseId = exerciseId;
        ExerciseNameSnapshot = exerciseName.Trim();
        MuscleGroupSnapshot = muscleGroup;
        EquipmentSnapshot = equipment;
        Position = position;
        if (supersetGroup is < 1 or > 10)
        {
            throw new ArgumentOutOfRangeException(nameof(supersetGroup));
        }

        if (!WorkoutRestDuration.IsValid(restSeconds))
        {
            throw new ArgumentOutOfRangeException(nameof(restSeconds));
        }

        SupersetGroup = supersetGroup;
        RestSeconds = restSeconds;

        for (int index = 0; index < sets.Count; index++)
        {
            _sets.Add(new WorkoutTemplateSet(Id, index, sets[index].Repetitions, sets[index].WeightKg, sets[index].SetType));
        }
    }

    public WorkoutTemplateExercise CloneFor(Guid templateId, int position)
    {
        List<(int Repetitions, decimal? WeightKg, WorkoutSetType SetType)> sets = _sets
            .OrderBy(set => set.Position)
            .Select(set => (set.TargetRepetitions, set.TargetWeightKg, set.SetType))
            .ToList();

        return new WorkoutTemplateExercise(
            templateId,
            ExerciseId,
            ExerciseNameSnapshot,
            MuscleGroupSnapshot,
            EquipmentSnapshot,
            position,
            sets,
            SupersetGroup,
            RestSeconds);
    }
}

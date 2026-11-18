namespace Fitplete.Domain.Training;

public enum WorkoutSessionStatus
{
    InProgress = 1,
    Completed = 2
}

public enum WorkoutSetType
{
    Normal = 1,
    Warmup = 2,
    Drop = 3,
    Failure = 4,
    Superset = 5
}

public sealed record WorkoutSessionSetInput(
    int? Repetitions,
    decimal? WeightKg,
    WorkoutSetType SetType,
    bool IsCompleted);

public sealed record WorkoutSessionExerciseInput(
    Guid ExerciseId,
    string ExerciseName,
    MuscleGroup MuscleGroup,
    EquipmentType Equipment,
    string? Notes,
    IReadOnlyList<WorkoutSessionSetInput> Sets,
    int? SupersetGroup = null,
    int RestSeconds = WorkoutRestDuration.DefaultSeconds);

public sealed class WorkoutSession
{
    private readonly List<WorkoutSessionExercise> _exercises = [];

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid? WorkoutTemplateId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Notes { get; private set; }
    public DateOnly WorkoutDate { get; private set; }
    public WorkoutSessionStatus Status { get; private set; }
    public DateTime StartedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }
    public DateTime? RestEndsAtUtc { get; private set; }
    public Guid? RestExerciseId { get; private set; }
    public int Revision { get; private set; }
    public IReadOnlyCollection<WorkoutSessionExercise> Exercises => _exercises.AsReadOnly();

    private WorkoutSession()
    {
    }

    public WorkoutSession(Guid userId, DateOnly workoutDate, string title, string? notes = null, Guid? templateId = null, DateTime? startedAtUtc = null)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("A user is required.", nameof(userId));
        }

        ValidateDate(workoutDate);
        Id = Guid.NewGuid();
        UserId = userId;
        WorkoutTemplateId = templateId;
        WorkoutDate = workoutDate;
        Status = WorkoutSessionStatus.InProgress;
        StartedAtUtc = startedAtUtc ?? DateTime.UtcNow;
        UpdatedAtUtc = StartedAtUtc;
        Revision = 1;
        SetDetails(title, notes);
    }

    public static WorkoutSession FromTemplate(Guid userId, DateOnly date, WorkoutTemplate template, DateTime? startedAtUtc = null)
    {
        ArgumentNullException.ThrowIfNull(template);
        if (template.UserId != userId)
        {
            throw new UnauthorizedAccessException("Workout template is not owned by the user.");
        }

        var session = new WorkoutSession(userId, date, template.Title, template.Notes, template.Id, startedAtUtc);
        List<WorkoutSessionExerciseInput> exercises = template.Exercises
            .OrderBy(exercise => exercise.Position)
            .Select(exercise => new WorkoutSessionExerciseInput(
                exercise.ExerciseId,
                exercise.ExerciseNameSnapshot,
                exercise.MuscleGroupSnapshot,
                exercise.EquipmentSnapshot,
                null,
                exercise.Sets.OrderBy(set => set.Position)
                    .Select(set => new WorkoutSessionSetInput(
                        set.TargetRepetitions, set.TargetWeightKg, set.SetType, false))
                    .ToList(),
                exercise.SupersetGroup,
                exercise.RestSeconds))
            .ToList();
        session.ReplaceExercises(exercises);
        return session;
    }

    public static WorkoutSession FromCompleted(Guid userId, DateOnly date, WorkoutSession previous, DateTime? startedAtUtc = null)
    {
        ArgumentNullException.ThrowIfNull(previous);
        if (previous.UserId != userId || previous.Status != WorkoutSessionStatus.Completed)
        {
            throw new UnauthorizedAccessException("The previous workout is not accessible.");
        }

        var session = new WorkoutSession(userId, date, previous.Title, previous.Notes, startedAtUtc: startedAtUtc);
        List<WorkoutSessionExerciseInput> exercises = previous.Exercises
            .OrderBy(exercise => exercise.Position)
            .Select(exercise => new WorkoutSessionExerciseInput(
                exercise.ExerciseId,
                exercise.ExerciseNameSnapshot,
                exercise.MuscleGroupSnapshot,
                exercise.EquipmentSnapshot,
                exercise.Notes,
                exercise.Sets.OrderBy(set => set.Position)
                    .Where(set => set.IsCompleted)
                    .Select(set => new WorkoutSessionSetInput(
                        set.Repetitions, set.WeightKg, set.SetType, false))
                    .ToList(),
                exercise.SupersetGroup,
                exercise.RestSeconds))
            .Where(exercise => exercise.Sets.Count > 0)
            .ToList();
        Dictionary<int, int> groupCounts = exercises.Where(exercise => exercise.SupersetGroup.HasValue)
            .GroupBy(exercise => exercise.SupersetGroup!.Value)
            .ToDictionary(group => group.Key, group => group.Count());
        exercises = exercises.Select(exercise =>
            exercise.SupersetGroup.HasValue && groupCounts[exercise.SupersetGroup.Value] < 2
                ? exercise with { SupersetGroup = null } : exercise).ToList();
        session.ReplaceExercises(exercises);
        return session;
    }

    public void EditCompleted(
        string title,
        string? notes,
        DateOnly workoutDate,
        IReadOnlyList<WorkoutSessionExerciseInput> exercises)
    {
        if (Status != WorkoutSessionStatus.Completed)
        {
            throw new InvalidOperationException("Only completed workouts can be corrected.");
        }

        ValidateDate(workoutDate);
        ValidateDetails(title, notes);
        ValidateExercises(exercises);
        if (!exercises.SelectMany(exercise => exercise.Sets).Any(set => set.IsCompleted))
        {
            throw new ArgumentException("A completed workout must retain at least one completed set.");
        }

        ReplaceExercisesCore(exercises);
        SetDetails(title, notes);
        WorkoutDate = workoutDate;
        Revision++;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Update(
        string title,
        string? notes,
        DateOnly workoutDate,
        DateTime? restEndsAtUtc,
        IReadOnlyList<WorkoutSessionExerciseInput> exercises,
        Guid? restExerciseId = null)
    {
        EnsureInProgress();
        ValidateDate(workoutDate);
        ValidateDetails(title, notes);
        ArgumentNullException.ThrowIfNull(exercises);
        DateTime? normalizedRest = restEndsAtUtc?.ToUniversalTime();
        if (normalizedRest.HasValue && (!restExerciseId.HasValue ||
            !exercises.Any(exercise => exercise.ExerciseId == restExerciseId.Value)))
        {
            throw new ArgumentException("The active rest timer must belong to an exercise.", nameof(restExerciseId));
        }

        ReplaceExercises(exercises);
        SetDetails(title, notes);
        WorkoutDate = workoutDate;
        RestEndsAtUtc = normalizedRest;
        RestExerciseId = normalizedRest.HasValue ? restExerciseId : null;
        Revision++;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void ReplaceExercises(IReadOnlyList<WorkoutSessionExerciseInput> exercises)
    {
        EnsureInProgress();
        ReplaceExercisesCore(exercises);
    }

    private void ReplaceExercisesCore(IReadOnlyList<WorkoutSessionExerciseInput> exercises)
    {
        ValidateExercises(exercises);

        SupersetRules.Validate(exercises.Select(exercise => exercise.SupersetGroup));

        Dictionary<Guid, WorkoutSessionExercise> existing = _exercises
            .ToDictionary(exercise => exercise.ExerciseId);
        List<WorkoutSessionExercise> replacement = new(exercises.Count);

        for (int index = 0; index < exercises.Count; index++)
        {
            WorkoutSessionExerciseInput input = exercises[index];
            if (existing.TryGetValue(input.ExerciseId, out WorkoutSessionExercise? previous))
            {
                previous.Update(index, input.Notes, input.Sets, input.SupersetGroup, input.RestSeconds);
                replacement.Add(previous);
            }
            else
            {
                replacement.Add(new WorkoutSessionExercise(Id, index, input));
            }
        }

        _exercises.Clear();
        _exercises.AddRange(replacement);
        UpdatedAtUtc = DateTime.UtcNow;
    }

    private static void ValidateExercises(IReadOnlyList<WorkoutSessionExerciseInput> exercises)
    {
        ArgumentNullException.ThrowIfNull(exercises);
        if (exercises.Count > 30)
        {
            throw new ArgumentException("A workout may contain at most 30 exercises.", nameof(exercises));
        }

        HashSet<Guid> ids = [];
        foreach (WorkoutSessionExerciseInput exercise in exercises)
        {
            if (exercise is null || exercise.ExerciseId == Guid.Empty || !ids.Add(exercise.ExerciseId))
            {
                throw new ArgumentException("Exercise IDs must be valid and unique.", nameof(exercises));
            }
            WorkoutSessionExercise.ValidateInput(exercise);
        }

    }

    public void Finish()
    {
        EnsureInProgress();
        if (_exercises.Count == 0 || !_exercises.SelectMany(exercise => exercise.Sets)
                .Any(set => set.IsCompleted))
        {
            throw new ArgumentException("Complete at least one set before finishing the workout.");
        }

        Status = WorkoutSessionStatus.Completed;
        CompletedAtUtc = DateTime.UtcNow;
        UpdatedAtUtc = CompletedAtUtc.Value;
        RestEndsAtUtc = null;
        RestExerciseId = null;
        Revision++;
    }

    private void EnsureInProgress()
    {
        if (Status != WorkoutSessionStatus.InProgress)
        {
            throw new InvalidOperationException("Completed workouts cannot be edited.");
        }
    }

    private void SetDetails(string title, string? notes)
    {
        ValidateDetails(title, notes);
        Title = title.Trim();
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }

    private static void ValidateDetails(string title, string? notes)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 150)
        {
            throw new ArgumentException("Workout title must contain 1 to 150 characters.", nameof(title));
        }

        if (notes is not null && notes.Trim().Length > 1000)
        {
            throw new ArgumentException("Workout notes must contain at most 1000 characters.", nameof(notes));
        }

    }

    private static void ValidateDate(DateOnly date)
    {
        if (date.Year is < 2000 or > 2100)
        {
            throw new ArgumentException("Workout date must be between 2000 and 2100.", nameof(date));
        }
    }
}

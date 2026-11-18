namespace Fitplete.Domain.Training;

public sealed class WorkoutTemplate
{
    private readonly List<WorkoutTemplateExercise> _exercises = [];

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Notes { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public int Revision { get; private set; }
    public IReadOnlyCollection<WorkoutTemplateExercise> Exercises => _exercises.AsReadOnly();

    private WorkoutTemplate()
    {
    }

    public WorkoutTemplate(Guid userId, string title, string? notes = null)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("A valid user is required.", nameof(userId));
        }

        Id = Guid.NewGuid();
        UserId = userId;
        CreatedAtUtc = DateTime.UtcNow;
        UpdatedAtUtc = CreatedAtUtc;
        Revision = 1;
        UpdateDetails(title, notes);
    }

    public void UpdateDetails(string title, string? notes)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 150)
        {
            throw new ArgumentException("Workout title must contain 1 to 150 characters.", nameof(title));
        }

        if (!string.IsNullOrWhiteSpace(notes) && notes.Trim().Length > 1000)
        {
            throw new ArgumentException("Workout notes must contain no more than 1000 characters.", nameof(notes));
        }

        Title = title.Trim();
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void ReplaceExercises(IReadOnlyList<WorkoutTemplateExercise> exercises)
    {
        ArgumentNullException.ThrowIfNull(exercises);

        if (exercises.Count is < 1 or > 30)
        {
            throw new ArgumentException("A template must contain 1 to 30 exercises.", nameof(exercises));
        }

        if (exercises.Any(exercise => exercise.WorkoutTemplateId != Id))
        {
            throw new ArgumentException("Exercises must belong to this template.", nameof(exercises));
        }

        Guid[] exerciseIds = exercises.Select(exercise => exercise.ExerciseId).ToArray();
        if (exerciseIds.Distinct().Count() != exerciseIds.Length)
        {
            throw new ArgumentException("An exercise may only appear once per template.", nameof(exercises));
        }

        SupersetRules.Validate(exercises.Select(exercise => exercise.SupersetGroup));
        _exercises.Clear();
        _exercises.AddRange(exercises);
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void UpdateFromCompletedSession(WorkoutSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (session.UserId != UserId || session.WorkoutTemplateId != Id ||
            session.Status != WorkoutSessionStatus.Completed)
        {
            throw new UnauthorizedAccessException("The completed workout does not belong to this template.");
        }

        var completedExercises = session.Exercises.OrderBy(exercise => exercise.Position)
            .Select(exercise => new
            {
                Exercise = exercise,
                Sets = exercise.Sets.OrderBy(set => set.Position)
                    .Where(set => set.IsCompleted && set.Repetitions.HasValue)
                    .Select(set => (set.Repetitions!.Value, set.WeightKg, set.SetType))
                    .ToList()
            })
            .Where(item => item.Sets.Count > 0)
            .ToList();
        Dictionary<int, int> groupCounts = completedExercises
            .Where(item => item.Exercise.SupersetGroup.HasValue)
            .GroupBy(item => item.Exercise.SupersetGroup!.Value)
            .ToDictionary(group => group.Key, group => group.Count());

        var exercises = completedExercises.Select((item, index) => new WorkoutTemplateExercise(
            Id, item.Exercise.ExerciseId, item.Exercise.ExerciseNameSnapshot,
            item.Exercise.MuscleGroupSnapshot, item.Exercise.EquipmentSnapshot,
            index, item.Sets,
            item.Exercise.SupersetGroup.HasValue &&
            groupCounts[item.Exercise.SupersetGroup.Value] >= 2
                ? item.Exercise.SupersetGroup : null,
            item.Exercise.RestSeconds)).ToList();

        ReplaceExercises(exercises);
        UpdateDetails(session.Title, session.Notes);
        IncrementRevision();
    }

    public void IncrementRevision()
    {
        if (Revision == int.MaxValue)
        {
            throw new InvalidOperationException("Workout template revision limit was reached.");
        }

        Revision++;
    }

    public WorkoutTemplate Duplicate()
    {
        string newTitle = Title.Length + 7 <= 150 ? $"{Title} (kopi)" : Title;
        var copy = new WorkoutTemplate(UserId, newTitle, Notes);
        List<WorkoutTemplateExercise> exercises = _exercises
            .OrderBy(exercise => exercise.Position)
            .Select((exercise, index) => exercise.CloneFor(copy.Id, index))
            .ToList();

        copy.ReplaceExercises(exercises);
        return copy;
    }
}

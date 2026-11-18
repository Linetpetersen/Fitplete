using Fitplete.Application.Training.DTOs;
using Fitplete.Application.Training.Exceptions;
using Fitplete.Application.Training.Interfaces;
using Fitplete.Domain.Training;

namespace Fitplete.Application.Training.Services;

public sealed class WorkoutTemplateService
{
    private const int PageSize = 25;
    private readonly IWorkoutTemplateRepository _repository;
    private readonly IWorkoutTemplateExerciseCatalog _catalog;

    public WorkoutTemplateService(
        IWorkoutTemplateRepository repository,
        IWorkoutTemplateExerciseCatalog catalog)
    {
        _repository = repository;
        _catalog = catalog;
    }

    public async Task<WorkoutTemplateSearchResponse> GetPageAsync(
        Guid userId,
        int page,
        CancellationToken cancellationToken = default)
    {
        ValidateUser(userId);
        if (page is < 1 or > 1000)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        IReadOnlyList<WorkoutTemplate> templates = await _repository.GetPageAsync(
            userId, page, PageSize + 1, cancellationToken);

        List<WorkoutTemplateSummaryResponse> items = templates.Take(PageSize)
            .Select(template => new WorkoutTemplateSummaryResponse(
                template.Id,
                template.Title,
                template.Exercises.Count,
                template.Exercises.Sum(exercise => exercise.Sets.Count),
                template.UpdatedAtUtc,
                template.Revision))
            .ToList();

        return new WorkoutTemplateSearchResponse(items, page, templates.Count > PageSize);
    }

    public async Task<WorkoutTemplateResponse?> GetByIdAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ValidateUser(userId);
        WorkoutTemplate? template = await _repository.GetByIdAsync(id, cancellationToken);
        return template is null || template.UserId != userId ? null : ToResponse(template);
    }

    public async Task<WorkoutTemplateResponse> CreateAsync(
        SaveWorkoutTemplateRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ValidateUser(userId);
        ValidateRequest(request);

        var template = new WorkoutTemplate(userId, request.Title, request.Notes);
        List<WorkoutTemplateExercise> exercises = await BuildExercisesAsync(
            template.Id, request.Exercises, userId, cancellationToken);
        template.ReplaceExercises(exercises);
        await _repository.AddAsync(template, cancellationToken);
        return ToResponse(template);
    }

    public async Task<WorkoutTemplateResponse> UpdateAsync(
        Guid id,
        SaveWorkoutTemplateRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ValidateUser(userId);
        ValidateRequest(request);
        WorkoutTemplate template = await FindOwnedAsync(id, userId, cancellationToken);
        CheckRevision(template, request.Revision);
        List<WorkoutTemplateExercise> exercises = await BuildExercisesAsync(
            template.Id, request.Exercises, userId, cancellationToken, template);
        template.UpdateDetails(request.Title, request.Notes);
        template.ReplaceExercises(exercises);
        template.IncrementRevision();
        await _repository.SaveAsync(cancellationToken);
        return ToResponse(template);
    }

    public async Task<WorkoutTemplateResponse> DuplicateAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ValidateUser(userId);
        WorkoutTemplate original = await FindOwnedAsync(id, userId, cancellationToken);
        WorkoutTemplate copy = original.Duplicate();
        await _repository.AddAsync(copy, cancellationToken);
        return ToResponse(copy);
    }

    public async Task DeleteAsync(
        Guid id, Guid userId, int? revision, CancellationToken cancellationToken = default)
    {
        ValidateUser(userId);
        WorkoutTemplate template = await FindOwnedAsync(id, userId, cancellationToken);
        CheckRevision(template, revision);
        await _repository.DeleteAsync(template, cancellationToken);
    }

    private static void CheckRevision(WorkoutTemplate template, int? expectedRevision)
    {
        if (expectedRevision is null or < 1)
        {
            throw new ArgumentException("A valid workout template revision is required.", nameof(expectedRevision));
        }

        if (template.Revision != expectedRevision.Value)
        {
            throw new WorkoutTemplateConflictException(
                "Workout template was changed elsewhere. Reload before saving or deleting.");
        }
    }

    private async Task<WorkoutTemplate> FindOwnedAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken)
    {
        WorkoutTemplate? template = await _repository.GetByIdAsync(id, cancellationToken);
        if (template is null)
        {
            throw new KeyNotFoundException("Workout template was not found.");
        }

        if (template.UserId != userId)
        {
            throw new WorkoutTemplateAccessDeniedException();
        }

        return template;
    }

    private async Task<List<WorkoutTemplateExercise>> BuildExercisesAsync(
        Guid templateId,
        IReadOnlyList<SaveWorkoutTemplateExerciseRequest> requests,
        Guid userId,
        CancellationToken cancellationToken,
        WorkoutTemplate? existingTemplate = null)
    {
        Guid[] ids = requests.Select(request => request.ExerciseId).ToArray();
        IReadOnlyList<Exercise> accessible = await _catalog.GetAvailableAsync(
            userId, ids, cancellationToken);
        Dictionary<Guid, Exercise> lookup = accessible.ToDictionary(exercise => exercise.Id);
        Dictionary<Guid, WorkoutTemplateExercise> existing = existingTemplate?.Exercises
            .ToDictionary(exercise => exercise.ExerciseId)
            ?? new Dictionary<Guid, WorkoutTemplateExercise>();
        var result = new List<WorkoutTemplateExercise>(requests.Count);

        for (int index = 0; index < requests.Count; index++)
        {
            SaveWorkoutTemplateExerciseRequest request = requests[index];
            existing.TryGetValue(request.ExerciseId, out WorkoutTemplateExercise? prior);
            lookup.TryGetValue(request.ExerciseId, out Exercise? exercise);
            if (prior is null && exercise is null)
            {
                throw new KeyNotFoundException("An exercise was not found or is not accessible.");
            }

            var sets = request.Sets.Select(set => (set.TargetRepetitions, set.TargetWeightKg, set.SetType)).ToList();
            result.Add(new WorkoutTemplateExercise(
                templateId,
                request.ExerciseId,
                prior?.ExerciseNameSnapshot ?? exercise!.Name,
                prior?.MuscleGroupSnapshot ?? exercise!.MuscleGroup,
                prior?.EquipmentSnapshot ?? exercise!.Equipment,
                index,
                sets,
                request.SupersetGroup,
                request.RestSeconds));
        }

        return result;
    }

    private static void ValidateRequest(SaveWorkoutTemplateRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Trim().Length > 150)
        {
            throw new ArgumentException("Workout title must contain 1 to 150 characters.");
        }

        if (!string.IsNullOrWhiteSpace(request.Notes) && request.Notes.Trim().Length > 1000)
        {
            throw new ArgumentException("Workout notes must contain no more than 1000 characters.");
        }

        if (request.Exercises is null || request.Exercises.Count is < 1 or > 30)
        {
            throw new ArgumentException("A workout must contain 1 to 30 exercises.");
        }

        SupersetRules.Validate(request.Exercises.Select(exercise => exercise?.SupersetGroup));
        var exerciseIds = new HashSet<Guid>();
        foreach (SaveWorkoutTemplateExerciseRequest exercise in request.Exercises)
        {
            if (exercise is null || exercise.ExerciseId == Guid.Empty || !exerciseIds.Add(exercise.ExerciseId))
            {
                throw new ArgumentException("Exercise IDs must be valid and unique.");
            }

            if (!WorkoutRestDuration.IsValid(exercise.RestSeconds) ||
                exercise.Sets is null || exercise.Sets.Count is < 1 or > 20)
            {
                throw new ArgumentException("Every exercise must have 1 to 20 sets.");
            }

            foreach (SaveWorkoutTemplateSetRequest set in exercise.Sets)
            {
                if (set is null || !Enum.IsDefined(set.SetType) || set.TargetRepetitions is < 1 or > 1000 ||
                    set.TargetWeightKg is < 0m or > 2000m ||
                    (set.TargetWeightKg.HasValue && decimal.Round(set.TargetWeightKg.Value, 2) != set.TargetWeightKg.Value))
                {
                    throw new ArgumentException("Planned sets have invalid repetitions, weight or set type.");
                }
            }
        }
    }

    private static void ValidateUser(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new UnauthorizedAccessException("Invalid user identity.");
        }
    }

    private static WorkoutTemplateResponse ToResponse(WorkoutTemplate template)
    {
        return new WorkoutTemplateResponse(
            template.Id,
            template.Title,
            template.Notes,
            template.UserId,
            template.CreatedAtUtc,
            template.UpdatedAtUtc,
            template.Exercises.OrderBy(exercise => exercise.Position)
                .Select(exercise => new WorkoutTemplateExerciseResponse(
                    exercise.Id,
                    exercise.ExerciseId,
                    exercise.ExerciseNameSnapshot,
                    exercise.MuscleGroupSnapshot,
                    exercise.EquipmentSnapshot,
                    exercise.Position,
                    exercise.Sets.OrderBy(set => set.Position)
                        .Select(set => new WorkoutTemplateSetResponse(
                            set.Id,
                            set.Position,
                            set.TargetRepetitions,
                            set.TargetWeightKg,
                            set.SetType))
                        .ToList(),
                    exercise.SupersetGroup,
                    exercise.RestSeconds))
                .ToList(),
            template.Revision);
    }
}

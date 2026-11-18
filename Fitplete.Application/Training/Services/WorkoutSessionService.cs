using Fitplete.Application.Training;
using Fitplete.Application.Training.DTOs;
using Fitplete.Application.Training.Exceptions;
using Fitplete.Application.Training.Interfaces;
using Fitplete.Domain.Training;

namespace Fitplete.Application.Training.Services;

public sealed class WorkoutSessionService
{
    private readonly IWorkoutSessionRepository _sessions;
    private readonly IWorkoutTemplateRepository _templates;
    private readonly IWorkoutTemplateExerciseCatalog _catalog;

    public WorkoutSessionService(
        IWorkoutSessionRepository sessions,
        IWorkoutTemplateRepository templates,
        IWorkoutTemplateExerciseCatalog catalog)
    {
        _sessions = sessions;
        _templates = templates;
        _catalog = catalog;
    }

    public Task<WorkoutSessionResponse> StartNowAsync(
        Guid userId, Guid? templateId, string? title,
        CancellationToken cancellationToken = default)
    {
        DateTime startedAtUtc = DateTime.UtcNow;
        return StartCoreAsync(userId,
            new StartWorkoutSessionRequest(templateId, WorkoutLocalTime.DateAt(startedAtUtc), title),
            startedAtUtc, cancellationToken);
    }

    public Task<WorkoutSessionResponse> StartAsync(
        Guid userId, StartWorkoutSessionRequest request, CancellationToken cancellationToken = default)
        => StartCoreAsync(userId, request, null, cancellationToken);

    private async Task<WorkoutSessionResponse> StartCoreAsync(
        Guid userId,
        StartWorkoutSessionRequest request,
        DateTime? startedAtUtc,
        CancellationToken cancellationToken)
    {
        ValidateUser(userId);
        ArgumentNullException.ThrowIfNull(request);
        if (request.WorkoutDate.Year is < 2000 or > 2100)
        {
            throw new ArgumentException("Workout date is invalid.");
        }

        WorkoutSession? active = await _sessions.GetActiveAsync(userId, cancellationToken);
        if (active is not null)
        {
            throw new WorkoutSessionConflictException("Finish or discard the active workout before starting another.");
        }

        WorkoutSession session;
        if (request.TemplateId.HasValue)
        {
            WorkoutTemplate? template = await _templates.GetByIdAsync(
                request.TemplateId.Value, cancellationToken);
            if (template is null || template.UserId != userId)
            {
                throw new KeyNotFoundException("Workout template was not found.");
            }

            session = WorkoutSession.FromTemplate(userId, request.WorkoutDate, template, startedAtUtc);
        }
        else
        {
            session = new WorkoutSession(
                userId, request.WorkoutDate,
                string.IsNullOrWhiteSpace(request.Title) ? "Ny træning" : request.Title, startedAtUtc: startedAtUtc);
        }

        await _sessions.AddAsync(session, cancellationToken);
        return ToResponse(session);
    }

    public async Task<WorkoutSessionResponse?> GetActiveAsync(
        Guid userId, CancellationToken cancellationToken = default)
    {
        ValidateUser(userId);
        WorkoutSession? session = await _sessions.GetActiveAsync(userId, cancellationToken);
        return session is null ? null : ToResponse(session);
    }

    public async Task<WorkoutSessionResponse?> GetByIdAsync(
        Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        ValidateUser(userId);
        WorkoutSession? session = await _sessions.GetByIdAsync(id, cancellationToken);
        return session is null || session.UserId != userId ? null : ToResponse(session);
    }

    public async Task<IReadOnlyList<WorkoutSessionSummaryResponse>> GetCompletedForDateAsync(
        Guid userId, DateOnly date, CancellationToken cancellationToken = default)
    {
        ValidateUser(userId);
        IReadOnlyList<WorkoutSession> sessions = await _sessions.GetCompletedForDateAsync(
            userId, date, 50, cancellationToken);
        return sessions.Select(session => new WorkoutSessionSummaryResponse(
            session.Id,
            session.Title,
            session.WorkoutDate,
            DateTime.SpecifyKind(session.CompletedAtUtc!.Value, DateTimeKind.Utc),
            session.Exercises.Count,
            session.Exercises.SelectMany(exercise => exercise.Sets).Count(set => set.IsCompleted),
            session.CompletedAtUtc.HasValue
                ? (int)Math.Clamp((session.CompletedAtUtc.Value - session.StartedAtUtc).TotalSeconds, 0, int.MaxValue)
                : null))
            .ToList();
    }

    public async Task<IReadOnlyList<WorkoutCalendarEntryResponse>> GetCalendarAsync(
        Guid userId, DateOnly from, DateOnly to,
        CancellationToken cancellationToken = default)
    {
        ValidateUser(userId);
        if (from > to || from.Year < 2000 || to.Year > 2100 ||
            to.DayNumber - from.DayNumber > 41)
        {
            throw new ArgumentException("Calendar range must be between 1 and 42 days.");
        }

        return await _sessions.GetCalendarAsync(userId, from, to, cancellationToken);
    }

    public async Task<WorkoutTrainingProfileResponse> GetProfileAsync(Guid userId, int page,
        CancellationToken cancellationToken = default)
    {
        ValidateUser(userId);
        if (page is < 1 or > 100000) throw new ArgumentOutOfRangeException(nameof(page));
        const int pageSize = 10;
        var result = await _sessions.GetProfilePageAsync(userId, page, pageSize, cancellationToken);
        return new WorkoutTrainingProfileResponse(result.TotalWorkouts,
            result.Sessions.Take(pageSize).Select(ToResponse).ToList(), page, result.Sessions.Count > pageSize);
    }

    public async Task<WorkoutHistoryPageResponse> GetHistoryAsync(
        Guid userId, int page, CancellationToken cancellationToken = default)
    {
        ValidateUser(userId);
        if (page is < 1 or > 100000)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        const int pageSize = 20;
        IReadOnlyList<WorkoutSessionSummaryResponse> results = await _sessions.GetHistoryPageAsync(
            userId, page, pageSize, cancellationToken);
        return new WorkoutHistoryPageResponse(results.Take(pageSize).ToList(), page,
            results.Count > pageSize);
    }

    public async Task<IReadOnlyList<WorkoutExerciseProgressResponse>> GetProgressAsync(
        Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        ValidateUser(userId);
        WorkoutSession session = await FindOwnedAsync(id, userId, cancellationToken);
        DateTime beforeUtc = session.CompletedAtUtc ?? session.StartedAtUtc;
        List<WorkoutExerciseProgressResponse> progress = [];
        foreach (WorkoutSessionExercise exercise in session.Exercises.OrderBy(item => item.Position))
        {
            WorkoutSession? previous = await _sessions.GetLastCompletedForExerciseAsync(
                userId, exercise.ExerciseId, session.WorkoutDate, beforeUtc, cancellationToken);
            WorkoutSessionExercise? previousExercise = previous?.Exercises
                .FirstOrDefault(item => item.ExerciseId == exercise.ExerciseId);
            WorkoutPreviousExerciseResponse? last = previous is null || previousExercise is null
                ? null
                : new WorkoutPreviousExerciseResponse(
                    previous.WorkoutDate,
                    previous.Title,
                    previousExercise.Sets.OrderBy(set => set.Position)
                        .Where(set => set.IsCompleted)
                        .Select(set => new WorkoutPreviousSetResponse(
                            set.Position, set.Repetitions, set.WeightKg, set.SetType))
                        .ToList());
            (decimal? bestWeight, decimal? bestEstimate) = await _sessions.GetPersonalRecordAsync(
                userId, exercise.ExerciseId, session.WorkoutDate, beforeUtc, cancellationToken);
            progress.Add(new WorkoutExerciseProgressResponse(exercise.ExerciseId,
                last, bestWeight, bestEstimate));
        }

        return progress;
    }

    public Task<WorkoutSessionResponse> RepeatNowAsync(
        Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        DateTime startedAtUtc = DateTime.UtcNow;
        return RepeatCoreAsync(id, userId,
            new RepeatWorkoutSessionRequest(WorkoutLocalTime.DateAt(startedAtUtc)), startedAtUtc, cancellationToken);
    }

    public Task<WorkoutSessionResponse> RepeatAsync(
        Guid id, Guid userId, RepeatWorkoutSessionRequest request,
        CancellationToken cancellationToken = default)
        => RepeatCoreAsync(id, userId, request, null, cancellationToken);

    private async Task<WorkoutSessionResponse> RepeatCoreAsync(
        Guid id, Guid userId, RepeatWorkoutSessionRequest request, DateTime? startedAtUtc,
        CancellationToken cancellationToken)
    {
        ValidateUser(userId);
        ArgumentNullException.ThrowIfNull(request);
        WorkoutSession source = await FindOwnedAsync(id, userId, cancellationToken);
        if (source.Status != WorkoutSessionStatus.Completed)
        {
            throw new WorkoutSessionConflictException("Only completed workouts can be repeated.");
        }

        if (await _sessions.GetActiveAsync(userId, cancellationToken) is not null)
        {
            throw new WorkoutSessionConflictException("Finish or discard the active workout first.");
        }

        WorkoutSession session = WorkoutSession.FromCompleted(userId, request.WorkoutDate, source, startedAtUtc);
        await _sessions.AddAsync(session, cancellationToken);
        return ToResponse(session);
    }

    public async Task<WorkoutSessionResponse> EditCompletedAsync(
        Guid id, Guid userId, SaveWorkoutSessionRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateUser(userId);
        ValidateSaveRequest(request);
        WorkoutSession session = await FindOwnedAsync(id, userId, cancellationToken);
        CheckRevision(session, request.Revision);
        if (session.Status != WorkoutSessionStatus.Completed)
        {
            throw new WorkoutSessionConflictException("Only completed workouts can be corrected here.");
        }

        List<WorkoutSessionExerciseInput> exercises = await BuildExerciseInputsAsync(
            session, userId, request, cancellationToken);
        session.EditCompleted(request.Title, request.Notes, request.WorkoutDate, exercises);
        await _sessions.SaveAsync(cancellationToken);
        return ToResponse(session);
    }

    public async Task DeleteCompletedAsync(
        Guid id, Guid userId, int revision, CancellationToken cancellationToken = default)
    {
        ValidateUser(userId);
        WorkoutSession session = await FindOwnedAsync(id, userId, cancellationToken);
        CheckRevision(session, revision);
        if (session.Status != WorkoutSessionStatus.Completed)
        {
            throw new WorkoutSessionConflictException("This workout is still in progress.");
        }

        await _sessions.DeleteAsync(session, cancellationToken);
    }

    public async Task<WorkoutSessionResponse> SaveAsync(
        Guid id, Guid userId, SaveWorkoutSessionRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateUser(userId);
        ValidateSaveRequest(request);
        WorkoutSession session = await FindOwnedAsync(id, userId, cancellationToken);
        CheckRevision(session, request.Revision);
        if (session.Status != WorkoutSessionStatus.InProgress)
        {
            throw new WorkoutSessionConflictException("Completed workouts cannot be edited.");
        }

        List<WorkoutSessionExerciseInput> exerciseInputs = await BuildExerciseInputsAsync(
            session, userId, request, cancellationToken);
        session.Update(request.Title, request.Notes, session.WorkoutDate,
            request.RestEndsAtUtc, exerciseInputs, request.RestExerciseId);
        await _sessions.SaveAsync(cancellationToken);
        return ToResponse(session);
    }

    public async Task<WorkoutSessionResponse> FinishAsync(
        Guid id, Guid userId, FinishWorkoutSessionRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateUser(userId);
        ArgumentNullException.ThrowIfNull(request);
        WorkoutSession session = await FindOwnedAsync(id, userId, cancellationToken);
        CheckRevision(session, request.Revision);
        if (session.Status != WorkoutSessionStatus.InProgress)
        {
            throw new WorkoutSessionConflictException("This workout is already completed.");
        }

        WorkoutTemplate? template = null;
        if (request.UpdateTemplate)
        {
            if (!session.WorkoutTemplateId.HasValue)
            {
                throw new WorkoutSessionConflictException("This workout did not originate from a template.");
            }

            template = await _templates.GetByIdAsync(session.WorkoutTemplateId.Value, cancellationToken);
            if (template is null || template.UserId != userId)
            {
                throw new WorkoutSessionConflictException("The original template is no longer available.");
            }
        }

        session.Finish();
        if (template is not null)
        {
            template.UpdateFromCompletedSession(session);
        }

        await _sessions.SaveAsync(cancellationToken);
        return ToResponse(session);
    }

    public async Task DiscardAsync(
        Guid id, Guid userId, int revision, CancellationToken cancellationToken = default)
    {
        ValidateUser(userId);
        WorkoutSession session = await FindOwnedAsync(id, userId, cancellationToken);
        CheckRevision(session, revision);
        if (session.Status != WorkoutSessionStatus.InProgress)
        {
            throw new WorkoutSessionConflictException("Completed workouts cannot be discarded.");
        }

        await _sessions.DeleteAsync(session, cancellationToken);
    }

    private async Task<List<WorkoutSessionExerciseInput>> BuildExerciseInputsAsync(
        WorkoutSession session, Guid userId, SaveWorkoutSessionRequest request,
        CancellationToken cancellationToken)
    {
        Dictionary<Guid, WorkoutSessionExercise> previous = session.Exercises
            .ToDictionary(exercise => exercise.ExerciseId);
        Guid[] newExerciseIds = request.Exercises
            .Where(exercise => !previous.ContainsKey(exercise.ExerciseId))
            .Select(exercise => exercise.ExerciseId).ToArray();

        IReadOnlyList<Exercise> available = newExerciseIds.Length == 0
            ? Array.Empty<Exercise>()
            : await _catalog.GetAvailableAsync(userId, newExerciseIds, cancellationToken);
        Dictionary<Guid, Exercise> catalog = available.ToDictionary(exercise => exercise.Id);

        List<WorkoutSessionExerciseInput> exerciseInputs = [];
        foreach (SaveWorkoutSessionExerciseRequest exercise in request.Exercises)
        {
            previous.TryGetValue(exercise.ExerciseId, out WorkoutSessionExercise? existing);
            catalog.TryGetValue(exercise.ExerciseId, out Exercise? source);
            if (existing is null && source is null)
            {
                throw new KeyNotFoundException("An exercise was not found or is not accessible.");
            }

            List<WorkoutSessionSetInput> sets = exercise.Sets
                .Select(set => new WorkoutSessionSetInput(
                    set.Repetitions, set.WeightKg, set.SetType, set.IsCompleted))
                .ToList();
            exerciseInputs.Add(new WorkoutSessionExerciseInput(
                exercise.ExerciseId,
                existing?.ExerciseNameSnapshot ?? source!.Name,
                existing?.MuscleGroupSnapshot ?? source!.MuscleGroup,
                existing?.EquipmentSnapshot ?? source!.Equipment,
                exercise.Notes,
                sets,
                exercise.SupersetGroup,
                exercise.RestSeconds));
        }

        return exerciseInputs;
    }

    private async Task<WorkoutSession> FindOwnedAsync(
        Guid id, Guid userId, CancellationToken cancellationToken)
    {
        WorkoutSession? session = await _sessions.GetByIdAsync(id, cancellationToken);
        if (session is null)
        {
            throw new KeyNotFoundException("Workout was not found.");
        }

        if (session.UserId != userId)
        {
            throw new WorkoutSessionAccessDeniedException();
        }

        return session;
    }

    private static void CheckRevision(WorkoutSession session, int revision)
    {
        if (revision != session.Revision)
        {
            throw new WorkoutSessionConflictException(
                "Workout was changed elsewhere. Reload it before saving.");
        }
    }

    private static void ValidateSaveRequest(SaveWorkoutSessionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Revision < 1 || string.IsNullOrWhiteSpace(request.Title) ||
            request.Title.Trim().Length > 150 ||
            (request.Notes is not null && request.Notes.Trim().Length > 1000) ||
            request.WorkoutDate.Year is < 2000 or > 2100 ||
            request.Exercises is null || request.Exercises.Count > 30)
        {
            throw new ArgumentException("Workout contains invalid fields.");
        }

        SupersetRules.Validate(request.Exercises.Select(exercise => exercise?.SupersetGroup));
        HashSet<Guid> ids = [];
        foreach (SaveWorkoutSessionExerciseRequest exercise in request.Exercises)
        {
            if (exercise is null || exercise.ExerciseId == Guid.Empty ||
                !ids.Add(exercise.ExerciseId) ||
                (exercise.Notes is not null && exercise.Notes.Trim().Length > 1000) ||
                !WorkoutRestDuration.IsValid(exercise.RestSeconds) ||
                exercise.Sets is null || exercise.Sets.Count is < 1 or > 20)
            {
                throw new ArgumentException("Workout exercises are invalid.");
            }

            foreach (SaveWorkoutSessionSetRequest set in exercise.Sets)
            {
                if (set is null)
                {
                    throw new ArgumentException("A workout set is missing.");
                }

                WorkoutSessionSet.Validate(new WorkoutSessionSetInput(
                    set.Repetitions, set.WeightKg, set.SetType, set.IsCompleted));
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

    private static WorkoutSessionResponse ToResponse(WorkoutSession session)
    {
        WorkoutSessionSet[] completed = session.Exercises
            .SelectMany(exercise => exercise.Sets)
            .Where(set => set.IsCompleted)
            .ToArray();
        return new WorkoutSessionResponse(
            session.Id,
            session.WorkoutTemplateId,
            session.Title,
            session.Notes,
            session.WorkoutDate,
            session.Status,
            session.Revision,
            DateTime.SpecifyKind(session.StartedAtUtc, DateTimeKind.Utc),
            DateTime.SpecifyKind(session.UpdatedAtUtc, DateTimeKind.Utc),
            session.CompletedAtUtc.HasValue ? DateTime.SpecifyKind(session.CompletedAtUtc.Value, DateTimeKind.Utc) : null,
            session.RestEndsAtUtc.HasValue ? DateTime.SpecifyKind(session.RestEndsAtUtc.Value, DateTimeKind.Utc) : null,
            completed.Length,
            completed.Sum(set => (set.WeightKg ?? 0m) * (set.Repetitions ?? 0)),
            session.Exercises.OrderBy(exercise => exercise.Position)
                .Select(exercise => new WorkoutSessionExerciseResponse(
                    exercise.Id,
                    exercise.ExerciseId,
                    exercise.ExerciseNameSnapshot,
                    exercise.MuscleGroupSnapshot,
                    exercise.EquipmentSnapshot,
                    exercise.Notes,
                    exercise.Position,
                    exercise.Sets.OrderBy(set => set.Position)
                        .Select(set => new WorkoutSessionSetResponse(
                            set.Id, set.Position, set.Repetitions, set.WeightKg,
                            set.SetType, set.IsCompleted)).ToList(),
                    exercise.SupersetGroup,
                    exercise.RestSeconds))
                .ToList(),
            session.CompletedAtUtc.HasValue
                ? (int)Math.Clamp((session.CompletedAtUtc.Value - session.StartedAtUtc).TotalSeconds, 0, int.MaxValue)
                : null,
            session.RestExerciseId);
    }
}

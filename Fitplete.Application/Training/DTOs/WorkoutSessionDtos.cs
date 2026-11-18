using Fitplete.Domain.Training;

namespace Fitplete.Application.Training.DTOs;

public sealed record StartWorkoutSessionRequest(Guid? TemplateId, DateOnly WorkoutDate, string? Title);

public sealed record SaveWorkoutSessionSetRequest(
    int? Repetitions,
    decimal? WeightKg,
    WorkoutSetType SetType,
    bool IsCompleted);

public sealed record SaveWorkoutSessionExerciseRequest(
    Guid ExerciseId,
    string? Notes,
    IReadOnlyList<SaveWorkoutSessionSetRequest> Sets,
    int? SupersetGroup = null,
    int RestSeconds = WorkoutRestDuration.DefaultSeconds);

public sealed record SaveWorkoutSessionRequest(
    int Revision,
    string Title,
    string? Notes,
    DateOnly WorkoutDate,
    DateTime? RestEndsAtUtc,
    IReadOnlyList<SaveWorkoutSessionExerciseRequest> Exercises,
    Guid? RestExerciseId = null);

public sealed record FinishWorkoutSessionRequest(int Revision, bool UpdateTemplate = false);

public sealed record WorkoutSessionSetResponse(
    Guid Id,
    int Position,
    int? Repetitions,
    decimal? WeightKg,
    WorkoutSetType SetType,
    bool IsCompleted);

public sealed record WorkoutSessionExerciseResponse(
    Guid Id,
    Guid ExerciseId,
    string ExerciseName,
    MuscleGroup MuscleGroup,
    EquipmentType Equipment,
    string? Notes,
    int Position,
    IReadOnlyList<WorkoutSessionSetResponse> Sets,
    int? SupersetGroup = null,
    int RestSeconds = WorkoutRestDuration.DefaultSeconds);

public sealed record WorkoutSessionResponse(
    Guid Id,
    Guid? WorkoutTemplateId,
    string Title,
    string? Notes,
    DateOnly WorkoutDate,
    WorkoutSessionStatus Status,
    int Revision,
    DateTime StartedAtUtc,
    DateTime UpdatedAtUtc,
    DateTime? CompletedAtUtc,
    DateTime? RestEndsAtUtc,
    int CompletedSetCount,
    decimal TotalVolumeKg,
    IReadOnlyList<WorkoutSessionExerciseResponse> Exercises,
    int? DurationSeconds = null,
    Guid? RestExerciseId = null);

public sealed record WorkoutCalendarEntryResponse(
    Guid Id,
    string Title,
    DateOnly WorkoutDate,
    WorkoutSessionStatus Status,
    int CompletedSetCount);

public sealed record WorkoutSessionSummaryResponse(
    Guid Id,
    string Title,
    DateOnly WorkoutDate,
    DateTime CompletedAtUtc,
    int ExerciseCount,
    int CompletedSetCount,
    int? DurationSeconds = null);

public sealed record RepeatWorkoutSessionRequest(DateOnly WorkoutDate);

public sealed record WorkoutTrainingProfileResponse(int TotalWorkouts,
    IReadOnlyList<WorkoutSessionResponse> Items, int Page, bool HasMore);

public sealed record WorkoutHistoryPageResponse(
    IReadOnlyList<WorkoutSessionSummaryResponse> Items,
    int Page,
    bool HasMore);

public sealed record WorkoutPreviousSetResponse(
    int Position,
    int? Repetitions,
    decimal? WeightKg,
    WorkoutSetType SetType);

public sealed record WorkoutPreviousExerciseResponse(
    DateOnly WorkoutDate,
    string WorkoutTitle,
    IReadOnlyList<WorkoutPreviousSetResponse> Sets);

public sealed record WorkoutExerciseProgressResponse(
    Guid ExerciseId,
    WorkoutPreviousExerciseResponse? Previous,
    decimal? BestWeightKg,
    decimal? BestEstimatedOneRepMaxKg);

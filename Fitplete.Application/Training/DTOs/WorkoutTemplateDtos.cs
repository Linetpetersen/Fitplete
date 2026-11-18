using Fitplete.Domain.Training;

namespace Fitplete.Application.Training.DTOs;

public sealed record SaveWorkoutTemplateSetRequest(int TargetRepetitions, decimal? TargetWeightKg, WorkoutSetType SetType = WorkoutSetType.Normal);

public sealed record SaveWorkoutTemplateExerciseRequest(
    Guid ExerciseId,
    IReadOnlyList<SaveWorkoutTemplateSetRequest> Sets,
    int? SupersetGroup = null,
    int RestSeconds = WorkoutRestDuration.DefaultSeconds);

public sealed record SaveWorkoutTemplateRequest(
    string Title,
    string? Notes,
    IReadOnlyList<SaveWorkoutTemplateExerciseRequest> Exercises,
    int? Revision = null);

public sealed record WorkoutTemplateSetResponse(
    Guid Id,
    int Position,
    int TargetRepetitions,
    decimal? TargetWeightKg, WorkoutSetType SetType = WorkoutSetType.Normal);

public sealed record WorkoutTemplateExerciseResponse(
    Guid Id,
    Guid ExerciseId,
    string ExerciseName,
    MuscleGroup MuscleGroup,
    EquipmentType Equipment,
    int Position,
    IReadOnlyList<WorkoutTemplateSetResponse> Sets,
    int? SupersetGroup = null,
    int RestSeconds = WorkoutRestDuration.DefaultSeconds);

public sealed record WorkoutTemplateResponse(
    Guid Id,
    string Title,
    string? Notes,
    Guid UserId,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    IReadOnlyList<WorkoutTemplateExerciseResponse> Exercises,
    int Revision);

public sealed record WorkoutTemplateSummaryResponse(
    Guid Id,
    string Title,
    int ExerciseCount,
    int SetCount,
    DateTime UpdatedAtUtc,
    int Revision);

public sealed record WorkoutTemplateSearchResponse(
    IReadOnlyList<WorkoutTemplateSummaryResponse> Items,
    int Page,
    bool HasMore);

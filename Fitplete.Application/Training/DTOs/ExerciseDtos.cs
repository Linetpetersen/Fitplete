using Fitplete.Domain.Training;

namespace Fitplete.Application.Training.DTOs;

public sealed record CreateExerciseRequest(
    string Name,
    MuscleGroup MuscleGroup,
    EquipmentType Equipment,
    string? Notes = null);

public sealed record UpdateExerciseRequest(
    string Name,
    MuscleGroup MuscleGroup,
    EquipmentType Equipment,
    string? Notes = null);

public sealed record ExerciseResponse(
    Guid Id,
    string Name,
    MuscleGroup MuscleGroup,
    EquipmentType Equipment,
    string? Notes,
    Guid? CreatedByUserId);

public sealed record ExerciseSearchResponse(
    IReadOnlyList<ExerciseResponse> Items,
    int Page,
    bool HasMore);

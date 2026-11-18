using Fitplete.Application.Training.DTOs;
using Fitplete.Domain.Training;

namespace Fitplete.Application.Training.Interfaces;

public interface IWorkoutSessionRepository
{
    Task<(int TotalWorkouts, IReadOnlyList<WorkoutSession> Sessions)> GetProfilePageAsync(
        Guid userId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<WorkoutSession?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<WorkoutSession?> GetActiveAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WorkoutSession>> GetCompletedForDateAsync(
        Guid userId, DateOnly date, int take, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WorkoutCalendarEntryResponse>> GetCalendarAsync(
        Guid userId, DateOnly from, DateOnly to,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WorkoutSessionSummaryResponse>> GetHistoryPageAsync(
        Guid userId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<WorkoutSession?> GetLastCompletedForExerciseAsync(
        Guid userId, Guid exerciseId, DateOnly workoutDate, DateTime beforeUtc, CancellationToken cancellationToken = default);
    Task<(decimal? BestWeightKg, decimal? BestEstimatedOneRepMaxKg)> GetPersonalRecordAsync(
        Guid userId, Guid exerciseId, DateOnly workoutDate, DateTime beforeUtc, CancellationToken cancellationToken = default);
    Task AddAsync(WorkoutSession session, CancellationToken cancellationToken = default);
    Task SaveAsync(CancellationToken cancellationToken = default);
    Task DeleteAsync(WorkoutSession session, CancellationToken cancellationToken = default);
}

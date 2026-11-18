using Fitplete.Application.Training.DTOs;
using Fitplete.Application.Training.Exceptions;
using Fitplete.Application.Training.Interfaces;
using Fitplete.Domain.Training;
using Fitplete.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Fitplete.Infrastructure.Repositories;

public sealed class WorkoutSessionRepository : IWorkoutSessionRepository
{
    private readonly FitpleteDbContext _context;

    public WorkoutSessionRepository(FitpleteDbContext context)
    {
        _context = context;
    }

    public async Task<WorkoutSession?> GetByIdAsync(
        Guid id, CancellationToken cancellationToken = default)
    {
        return await WithExercises()
            .FirstOrDefaultAsync(session => session.Id == id, cancellationToken);
    }

    public async Task<WorkoutSession?> GetActiveAsync(
        Guid userId, CancellationToken cancellationToken = default)
    {
        return await WithExercises()
            .FirstOrDefaultAsync(session => session.UserId == userId &&
                session.Status == WorkoutSessionStatus.InProgress, cancellationToken);
    }

    public async Task<IReadOnlyList<WorkoutSession>> GetCompletedForDateAsync(
        Guid userId, DateOnly date, int take, CancellationToken cancellationToken = default)
    {
        return await _context.WorkoutSessions.AsNoTracking()
            .Where(session => session.UserId == userId && session.WorkoutDate == date &&
                session.Status == WorkoutSessionStatus.Completed)
            .OrderByDescending(session => session.CompletedAtUtc)
            .ThenBy(session => session.Id)
            .Take(Math.Clamp(take, 1, 50))
            .Include(session => session.Exercises)
            .ThenInclude(exercise => exercise.Sets)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<WorkoutCalendarEntryResponse>> GetCalendarAsync(
        Guid userId, DateOnly from, DateOnly to,
        CancellationToken cancellationToken = default)
    {
        return await _context.WorkoutSessions.AsNoTracking()
            .Where(session => session.UserId == userId &&
                session.WorkoutDate >= from && session.WorkoutDate <= to)
            .Where(session => session.Status == WorkoutSessionStatus.Completed ||
                session.Exercises.Any(exercise =>
                    exercise.Sets.Any(set => set.IsCompleted)))
            .OrderBy(session => session.WorkoutDate)
            .ThenBy(session => session.StartedAtUtc)
            .Take(200)
            .Select(session => new WorkoutCalendarEntryResponse(
                session.Id,
                session.Title,
                session.WorkoutDate,
                session.Status,
                session.Exercises.SelectMany(exercise => exercise.Sets)
                    .Count(set => set.IsCompleted)))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<WorkoutSessionSummaryResponse>> GetHistoryPageAsync(
        Guid userId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        return await _context.WorkoutSessions.AsNoTracking()
            .Where(session => session.UserId == userId &&
                session.Status == WorkoutSessionStatus.Completed)
            .OrderByDescending(session => session.WorkoutDate)
            .ThenByDescending(session => session.CompletedAtUtc)
            .ThenBy(session => session.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize + 1)
            .Select(session => new WorkoutSessionSummaryResponse(
                session.Id,
                session.Title,
                session.WorkoutDate,
                session.CompletedAtUtc!.Value,
                session.Exercises.Count,
                session.Exercises.SelectMany(exercise => exercise.Sets)
                    .Count(set => set.IsCompleted),
                EF.Functions.DateDiffSecond(session.StartedAtUtc, session.CompletedAtUtc!.Value)))
            .ToListAsync(cancellationToken);
    }

    public async Task<WorkoutSession?> GetLastCompletedForExerciseAsync(
        Guid userId, Guid exerciseId, DateOnly workoutDate, DateTime beforeUtc,
        CancellationToken cancellationToken = default)
    {
        return await WithExercises().AsNoTracking()
            .Where(session => session.UserId == userId &&
                session.Status == WorkoutSessionStatus.Completed &&
                (session.WorkoutDate < workoutDate ||
                 (session.WorkoutDate == workoutDate && session.CompletedAtUtc < beforeUtc)) &&
                session.Exercises.Any(exercise => exercise.ExerciseId == exerciseId &&
                    exercise.Sets.Any(set => set.IsCompleted)))
            .OrderByDescending(session => session.WorkoutDate)
            .ThenByDescending(session => session.CompletedAtUtc)
            .ThenBy(session => session.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<(decimal? BestWeightKg, decimal? BestEstimatedOneRepMaxKg)> GetPersonalRecordAsync(
        Guid userId, Guid exerciseId, DateOnly workoutDate, DateTime beforeUtc,
        CancellationToken cancellationToken = default)
    {
        var sets = from session in _context.WorkoutSessions.AsNoTracking()
                   join exercise in _context.WorkoutSessionExercises.AsNoTracking()
                       on session.Id equals exercise.WorkoutSessionId
                   join set in _context.WorkoutSessionSets.AsNoTracking()
                       on exercise.Id equals set.WorkoutSessionExerciseId
                   where session.UserId == userId &&
                         session.Status == WorkoutSessionStatus.Completed &&
                         (session.WorkoutDate < workoutDate ||
                          (session.WorkoutDate == workoutDate && session.CompletedAtUtc < beforeUtc)) &&
                         exercise.ExerciseId == exerciseId &&
                         set.IsCompleted &&
                         (set.SetType == WorkoutSetType.Normal ||
                          set.SetType == WorkoutSetType.Failure) &&
                         set.WeightKg.HasValue && set.Repetitions.HasValue
                   select set;

        decimal? bestWeight = await sets.Select(set => set.WeightKg)
            .MaxAsync(cancellationToken);
        decimal? bestEstimate = await sets.Where(set => set.Repetitions <= 12)
            .Select(set => (decimal?)(set.WeightKg!.Value *
                (1m + set.Repetitions!.Value / 30m)))
            .MaxAsync(cancellationToken);
        return (bestWeight, bestEstimate.HasValue
            ? decimal.Round(bestEstimate.Value, 1)
            : null);
    }

    public async Task<(int TotalWorkouts, IReadOnlyList<WorkoutSession> Sessions)> GetProfilePageAsync(
        Guid userId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        IQueryable<WorkoutSession> query = _context.WorkoutSessions.AsNoTracking()
            .Where(session => session.UserId == userId && session.Status == WorkoutSessionStatus.Completed);
        int count = await query.CountAsync(cancellationToken);
        List<WorkoutSession> sessions = await query.OrderByDescending(session => session.WorkoutDate)
            .ThenByDescending(session => session.CompletedAtUtc).ThenBy(session => session.Id)
            .Skip((page - 1) * pageSize).Take(pageSize + 1)
            .Include(session => session.Exercises).ThenInclude(exercise => exercise.Sets)
            .AsSplitQuery().ToListAsync(cancellationToken);
        return (count, sessions);
    }

    public async Task AddAsync(WorkoutSession session, CancellationToken cancellationToken = default)
    {
        await _context.WorkoutSessions.AddAsync(session, cancellationToken);
        await SaveAsync(cancellationToken);
    }

    public async Task SaveAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new WorkoutSessionConflictException(
                "Workout or its source template changed in another session. Reload before saving.");
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqlException sql &&
                sql.Number is 2601 or 2627)
        {
            throw new WorkoutSessionConflictException(
                "There is already an active workout or a conflicting workout record.");
        }
    }

    public async Task DeleteAsync(WorkoutSession session, CancellationToken cancellationToken = default)
    {
        _context.WorkoutSessions.Remove(session);
        await SaveAsync(cancellationToken);
    }

    private IQueryable<WorkoutSession> WithExercises()
    {
        return _context.WorkoutSessions
            .Include(session => session.Exercises)
            .ThenInclude(exercise => exercise.Sets)
            .AsSplitQuery();
    }
}

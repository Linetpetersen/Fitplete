using Fitplete.Application.Training.Interfaces;
using Fitplete.Domain.Training;
using Fitplete.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fitplete.Infrastructure.Repositories;

public sealed class ExerciseRepository : IExerciseRepository
{
    private readonly FitpleteDbContext _context;

    public ExerciseRepository(FitpleteDbContext context)
    {
        _context = context;
    }

    public async Task<Exercise?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Exercises.FirstOrDefaultAsync(
            exercise => exercise.Id == id,
            cancellationToken);
    }

    public async Task<IReadOnlyList<Exercise>> SearchAsync(
        Guid userId,
        bool mineOnly,
        string? searchTerm,
        MuscleGroup? muscleGroup,
        int page,
        int take,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Exercise> query = _context.Exercises.AsNoTracking();

        if (mineOnly)
        {
            query = query.Where(exercise => exercise.CreatedByUserId == userId);
        }
        else
        {
            query = query.Where(exercise => exercise.CreatedByUserId == null);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(exercise => exercise.Name.Contains(searchTerm));
        }

        if (muscleGroup.HasValue)
        {
            query = query.Where(exercise => exercise.MuscleGroup == muscleGroup.Value);
        }

        return await query
            .OrderBy(exercise => exercise.Name)
            .ThenBy(exercise => exercise.Id)
            .Skip((page - 1) * 25)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Exercise>> SearchLibraryAsync(Guid userId, string? searchTerm,
        MuscleGroup? muscleGroup, int page, int take, CancellationToken cancellationToken = default)
    {
        IQueryable<Exercise> query = _context.Exercises.AsNoTracking()
            .Where(exercise => exercise.CreatedByUserId == null || exercise.CreatedByUserId == userId);
        if (!string.IsNullOrWhiteSpace(searchTerm)) query = query.Where(exercise => exercise.Name.Contains(searchTerm));
        if (muscleGroup.HasValue) query = query.Where(exercise => exercise.MuscleGroup == muscleGroup.Value);
        return await query.OrderBy(exercise => exercise.Name).ThenBy(exercise => exercise.Id)
            .Skip((page - 1) * 25).Take(take).ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        Exercise exercise,
        CancellationToken cancellationToken = default)
    {
        await _context.Exercises.AddAsync(exercise, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        Exercise exercise,
        CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        Exercise exercise,
        CancellationToken cancellationToken = default)
    {
        _context.Exercises.Remove(exercise);
        await _context.SaveChangesAsync(cancellationToken);
    }
}

using Fitplete.Application.Training.Exceptions;
using Fitplete.Application.Training.Interfaces;
using Fitplete.Domain.Training;
using Fitplete.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fitplete.Infrastructure.Repositories;

public sealed class WorkoutTemplateRepository : IWorkoutTemplateRepository
{
    private readonly FitpleteDbContext _context;

    public WorkoutTemplateRepository(FitpleteDbContext context)
    {
        _context = context;
    }

    public async Task<WorkoutTemplate?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.WorkoutTemplates
            .Include(template => template.Exercises)
            .ThenInclude(exercise => exercise.Sets)
            .AsSplitQuery()
            .FirstOrDefaultAsync(template => template.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<WorkoutTemplate>> GetPageAsync(
        Guid userId,
        int page,
        int take,
        CancellationToken cancellationToken = default)
    {
        return await _context.WorkoutTemplates.AsNoTracking()
            .Where(template => template.UserId == userId)
            .OrderByDescending(template => template.UpdatedAtUtc)
            .ThenBy(template => template.Id)
            .Skip((page - 1) * 25)
            .Take(take)
            .Include(template => template.Exercises)
            .ThenInclude(exercise => exercise.Sets)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(WorkoutTemplate template, CancellationToken cancellationToken = default)
    {
        await _context.WorkoutTemplates.AddAsync(template, cancellationToken);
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
            throw new WorkoutTemplateConflictException(
                "Workout template was changed or deleted elsewhere. Reload before trying again.");
        }
    }

    public async Task DeleteAsync(WorkoutTemplate template, CancellationToken cancellationToken = default)
    {
        _context.WorkoutTemplates.Remove(template);
        await SaveAsync(cancellationToken);
    }
}

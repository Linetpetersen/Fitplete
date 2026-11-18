using Fitplete.Application.Training.Interfaces;
using Fitplete.Domain.Training;
using Fitplete.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fitplete.Infrastructure.Repositories;

public sealed class WorkoutTemplateExerciseCatalog : IWorkoutTemplateExerciseCatalog
{
    private readonly FitpleteDbContext _context;

    public WorkoutTemplateExerciseCatalog(FitpleteDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Exercise>> GetAvailableAsync(
        Guid userId,
        IReadOnlyCollection<Guid> exerciseIds,
        CancellationToken cancellationToken = default)
    {
        Guid[] ids = exerciseIds.Distinct().ToArray();
        return await _context.Exercises.AsNoTracking()
            .Where(exercise => ids.Contains(exercise.Id) &&
                (exercise.CreatedByUserId == null || exercise.CreatedByUserId == userId))
            .ToListAsync(cancellationToken);
    }
}

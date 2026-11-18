using Fitplete.Domain.Training;

namespace Fitplete.Application.Training.Interfaces;

public interface IWorkoutTemplateRepository
{
    Task<WorkoutTemplate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WorkoutTemplate>> GetPageAsync(Guid userId, int page, int take, CancellationToken cancellationToken = default);
    Task AddAsync(WorkoutTemplate template, CancellationToken cancellationToken = default);
    Task SaveAsync(CancellationToken cancellationToken = default);
    Task DeleteAsync(WorkoutTemplate template, CancellationToken cancellationToken = default);
}

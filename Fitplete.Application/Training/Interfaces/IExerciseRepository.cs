using Fitplete.Domain.Training;

namespace Fitplete.Application.Training.Interfaces;

public interface IExerciseRepository
{
    Task<IReadOnlyList<Exercise>> SearchLibraryAsync(Guid userId, string? searchTerm,
        MuscleGroup? muscleGroup, int page, int take, CancellationToken cancellationToken = default);
    Task<Exercise?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Exercise>> SearchAsync(
        Guid userId,
        bool mineOnly,
        string? searchTerm,
        MuscleGroup? muscleGroup,
        int page,
        int take,
        CancellationToken cancellationToken = default);

    Task AddAsync(Exercise exercise, CancellationToken cancellationToken = default);
    Task UpdateAsync(Exercise exercise, CancellationToken cancellationToken = default);
    Task DeleteAsync(Exercise exercise, CancellationToken cancellationToken = default);
}

using Fitplete.Domain.Training;

namespace Fitplete.Application.Training.Interfaces;

public interface IWorkoutTemplateExerciseCatalog
{
    Task<IReadOnlyList<Exercise>> GetAvailableAsync(
        Guid userId,
        IReadOnlyCollection<Guid> exerciseIds,
        CancellationToken cancellationToken = default);
}

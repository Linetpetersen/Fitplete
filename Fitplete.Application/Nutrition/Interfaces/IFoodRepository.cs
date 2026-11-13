using Fitplete.Domain.Nutrition;

namespace Fitplete.Application.Nutrition.Interfaces;

public interface IFoodRepository
{
    Task<Food?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Food>> SearchAsync(
        string? searchTerm,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Food food,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        Food food,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Food food,
        CancellationToken cancellationToken = default);
}

using Fitplete.Domain.Nutrition.Meals;

namespace Fitplete.Application.Nutrition.Meals.Interfaces;

public interface IMealEntryRepository
{
    Task<MealEntry?> GetByIdForUserAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MealEntry>> GetForDateAsync(
        Guid userId,
        DateOnly date,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MealEntry>> GetForRangeAsync(
        Guid userId,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        MealEntry entry,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        MealEntry entry,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        MealEntry entry,
        CancellationToken cancellationToken = default);
}

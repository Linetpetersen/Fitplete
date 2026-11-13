using Fitplete.Domain.Nutrition;

namespace Fitplete.Application.Nutrition.Goals.Interfaces;

public interface INutritionGoalRepository
{
    Task<NutritionGoal?> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        NutritionGoal goal,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        NutritionGoal goal,
        CancellationToken cancellationToken = default);
}

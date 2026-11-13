using Fitplete.Application.Nutrition.Goals.Interfaces;
using Fitplete.Domain.Nutrition;
using Fitplete.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fitplete.Infrastructure.Repositories;

public sealed class NutritionGoalRepository : INutritionGoalRepository
{
    private readonly FitpleteDbContext _context;

    public NutritionGoalRepository(FitpleteDbContext context)
    {
        _context = context;
    }

    public async Task<NutritionGoal?> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.NutritionGoals.FirstOrDefaultAsync(
            goal => goal.UserId == userId,
            cancellationToken);
    }

    public async Task AddAsync(
        NutritionGoal goal,
        CancellationToken cancellationToken = default)
    {
        await _context.NutritionGoals.AddAsync(goal, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        NutritionGoal goal,
        CancellationToken cancellationToken = default)
    {
        _context.NutritionGoals.Update(goal);
        await _context.SaveChangesAsync(cancellationToken);
    }
}

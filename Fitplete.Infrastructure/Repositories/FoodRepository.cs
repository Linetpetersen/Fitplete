using Fitplete.Application.Nutrition.Interfaces;
using Fitplete.Domain.Nutrition;
using Fitplete.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fitplete.Infrastructure.Repositories;

public sealed class FoodRepository : IFoodRepository
{
    private readonly FitpleteDbContext _context;

    public FoodRepository(FitpleteDbContext context)
    {
        _context = context;
    }

    public async Task<Food?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        Food? food = await _context.Foods
            .FirstOrDefaultAsync(
                food => food.Id == id,
                cancellationToken);

        return food;
    }

    public async Task<IReadOnlyList<Food>> SearchAsync(
        string? searchTerm,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(searchTerm) || searchTerm.Trim().Length < 2)
        {
            return [];
        }

        string term = searchTerm.Trim();
        IQueryable<Food> query = _context.Foods.AsNoTracking()
            .Where(food => food.Name.StartsWith(term) ||
                (food.Brand != null && food.Brand.StartsWith(term)));

        List<Food> foods = await query
            .OrderBy(food => food.Name)
            .ThenBy(food => food.Brand)
            .ThenBy(food => food.Id)
            .Take(25)
            .ToListAsync(cancellationToken);

        return foods;
    }

    public async Task AddAsync(
        Food food,
        CancellationToken cancellationToken = default)
    {
        await _context.Foods.AddAsync(
            food,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        Food food,
        CancellationToken cancellationToken = default)
    {
        _context.Foods.Update(food);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        Food food,
        CancellationToken cancellationToken = default)
    {
        _context.Foods.Remove(food);

        await _context.SaveChangesAsync(cancellationToken);
    }
}

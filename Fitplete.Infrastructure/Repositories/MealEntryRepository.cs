using Fitplete.Application.Nutrition.Meals.Interfaces;
using Fitplete.Domain.Nutrition.Meals;
using Fitplete.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fitplete.Infrastructure.Repositories;

public sealed class MealEntryRepository : IMealEntryRepository
{
    private readonly FitpleteDbContext _context;

    public MealEntryRepository(FitpleteDbContext context)
    {
        _context = context;
    }

    public async Task<MealEntry?> GetByIdForUserAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.MealEntries.FirstOrDefaultAsync(
            entry => entry.Id == id && entry.UserId == userId,
            cancellationToken);
    }

    public async Task<IReadOnlyList<MealEntry>> GetForDateAsync(
        Guid userId,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        return await _context.MealEntries.AsNoTracking()
            .Where(entry => entry.UserId == userId && entry.Date == date)
            .OrderBy(entry => entry.MealType)
            .ThenBy(entry => entry.NameSnapshot)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MealEntry>> GetForRangeAsync(
        Guid userId,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default)
    {
        return await _context.MealEntries.AsNoTracking()
            .Where(entry => entry.UserId == userId &&
                entry.Date >= from && entry.Date <= to)
            .OrderBy(entry => entry.Date)
            .ThenBy(entry => entry.MealType)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        MealEntry entry,
        CancellationToken cancellationToken = default)
    {
        await _context.MealEntries.AddAsync(entry, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        MealEntry entry,
        CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        MealEntry entry,
        CancellationToken cancellationToken = default)
    {
        _context.MealEntries.Remove(entry);
        await _context.SaveChangesAsync(cancellationToken);
    }
}

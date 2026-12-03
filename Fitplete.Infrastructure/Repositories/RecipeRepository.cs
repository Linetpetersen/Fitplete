using Fitplete.Application.Nutrition.Interfaces;
using Fitplete.Application.Nutrition.Exceptions;
using Fitplete.Domain.Nutrition;
using Fitplete.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fitplete.Infrastructure.Repositories;

public sealed class RecipeRepository : IRecipeRepository
{
    private readonly FitpleteDbContext _context;

    public RecipeRepository(FitpleteDbContext context)
    {
        _context = context;
    }

    public async Task<Recipe?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Recipes
            .Include(recipe => recipe.Ingredients)
            .FirstOrDefaultAsync(recipe => recipe.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Recipe>> SearchAsync(
        string? searchTerm,
        CancellationToken cancellationToken = default)
    {
        string term = searchTerm?.Trim() ?? string.Empty;
        if (term.Length < 2)
        {
            return [];
        }

        List<Recipe> recipes = await _context.Recipes
            .AsNoTracking()
            .Where(recipe => recipe.Name.StartsWith(term))
            .OrderBy(recipe => recipe.Name)
            .ThenBy(recipe => recipe.Id)
            .Take(25)
            .Include(recipe => recipe.Ingredients)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return recipes;
    }

    public async Task AddAsync(
        Recipe recipe,
        CancellationToken cancellationToken = default)
    {
        await _context.Recipes.AddAsync(recipe, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        Recipe recipe,
        CancellationToken cancellationToken = default)
    {
        await SaveAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        Recipe recipe,
        CancellationToken cancellationToken = default)
    {
        _context.Recipes.Remove(recipe);
        await SaveAsync(cancellationToken);
    }

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new RecipeConflictException();
        }
    }
}

using Fitplete.Application.Nutrition.Interfaces;
using Fitplete.Application.Nutrition.Services;
using Fitplete.Domain.Nutrition;
using NUnit.Framework;

namespace Fitplete.Tests.Nutrition;

[TestFixture]
public sealed class FoodSearchGuardTests
{
    [Test]
    public async Task SearchAsync_NoSearchTerm_DoesNotQueryCatalog()
    {
        var repository = new SpyFoodRepository();
        var service = new FoodService(repository);

        var result = await service.SearchAsync(null);

        Assert.That(result, Is.Empty);
        Assert.That(repository.SearchCalls, Is.Zero);
    }

    [Test]
    public async Task SearchAsync_SingleCharacter_DoesNotQueryCatalog()
    {
        var repository = new SpyFoodRepository();
        var service = new FoodService(repository);

        var result = await service.SearchAsync("h");

        Assert.That(result, Is.Empty);
        Assert.That(repository.SearchCalls, Is.Zero);
    }

    [Test]
    public async Task SearchAsync_AtLeastTwoCharacters_QueriesCatalog()
    {
        var repository = new SpyFoodRepository();
        var service = new FoodService(repository);

        await service.SearchAsync("hav");

        Assert.That(repository.SearchCalls, Is.EqualTo(1));
        Assert.That(repository.LastSearch, Is.EqualTo("hav"));
    }

    private sealed class SpyFoodRepository : IFoodRepository
    {
        public int SearchCalls { get; private set; }
        public string? LastSearch { get; private set; }

        public Task<Food?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<Food?>(null);
        }

        public Task<IReadOnlyList<Food>> SearchAsync(
            string? searchTerm, CancellationToken cancellationToken = default)
        {
            SearchCalls++;
            LastSearch = searchTerm;
            IReadOnlyList<Food> foods = [];
            return Task.FromResult(foods);
        }

        public Task AddAsync(Food food, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Food food, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task DeleteAsync(Food food, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }
}

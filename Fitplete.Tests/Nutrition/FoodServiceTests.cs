using Fitplete.Application.Nutrition.DTOs;
using Fitplete.Application.Nutrition.Exceptions;
using Fitplete.Application.Nutrition.Interfaces;
using Fitplete.Application.Nutrition.Services;
using Fitplete.Domain.Nutrition;
using NUnit.Framework;

namespace Fitplete.Tests.Nutrition;

[TestFixture]
public sealed class FoodServiceTests
{
    private static CreateFoodRequest CreateOatsRequest()
    {
        return new CreateFoodRequest(
            "Oats",
            370m,
            13m,
            60m,
            7m,
            10m);
    }

    [Test]
    public async Task CreateAsync_ValidFood_SavesFood()
    {
        var repository = new FakeFoodRepository();
        var service = new FoodService(repository);
        Guid userId = Guid.NewGuid();

        FoodResponse created = await service.CreateAsync(
            CreateOatsRequest(),
            userId);

        Food? stored = await repository.GetByIdAsync(created.Id);

        Assert.That(stored, Is.Not.Null);
        Assert.That(stored!.Name, Is.EqualTo("Oats"));
        Assert.That(created.CreatedByUserId, Is.EqualTo(userId));
    }

    [Test]
    public async Task GetByIdAsync_ExistingFood_ReturnsFood()
    {
        var service = new FoodService(new FakeFoodRepository());

        FoodResponse created = await service.CreateAsync(
            CreateOatsRequest());

        FoodResponse? result = await service.GetByIdAsync(
            created.Id);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Id, Is.EqualTo(created.Id));
    }

    [Test]
    public async Task GetByIdAsync_MissingFood_ReturnsNull()
    {
        var service = new FoodService(new FakeFoodRepository());

        FoodResponse? result = await service.GetByIdAsync(
            Guid.NewGuid());

        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task SearchAsync_Name_ReturnsMatchingFoods()
    {
        var service = new FoodService(new FakeFoodRepository());

        await service.CreateAsync(CreateOatsRequest());

        await service.CreateAsync(
            new CreateFoodRequest(
                "Rice",
                360m,
                7m,
                80m,
                1m,
                1m));

        IReadOnlyList<FoodResponse> results =
            await service.SearchAsync("oat");

        Assert.That(results, Has.Count.EqualTo(1));
        Assert.That(results[0].Name, Is.EqualTo("Oats"));
    }

    [Test]
    public async Task UpdateAsync_ExistingFood_ChangesValues()
    {
        var service = new FoodService(new FakeFoodRepository());

        Guid owner = Guid.NewGuid();
        FoodResponse created = await service.CreateAsync(
            CreateOatsRequest(), owner);

        var request = new UpdateFoodRequest(
            "Wholegrain Oats",
            380m,
            14m,
            61m,
            8m,
            11m);

        FoodResponse updated = await service.UpdateAsync(
            created.Id, owner,
            request);

        Assert.That(updated.Name, Is.EqualTo("Wholegrain Oats"));
        Assert.That(updated.CaloriesPer100g, Is.EqualTo(380m));
        Assert.That(updated.ProteinPer100g, Is.EqualTo(14m));
    }

    [Test]
    public async Task DeleteAsync_ExistingFood_RemovesFood()
    {
        var service = new FoodService(new FakeFoodRepository());

        Guid owner = Guid.NewGuid();
        FoodResponse created = await service.CreateAsync(
            CreateOatsRequest(), owner);

        await service.DeleteAsync(created.Id, owner);

        FoodResponse? result = await service.GetByIdAsync(
            created.Id);

        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task CalculateNutritionAsync_150Grams_ScalesValues()
    {
        var service = new FoodService(new FakeFoodRepository());

        FoodResponse created = await service.CreateAsync(
            CreateOatsRequest());

        NutritionValues result =
            await service.CalculateNutritionAsync(
                created.Id,
                150m);

        Assert.That(result.Calories, Is.EqualTo(555m));
        Assert.That(result.Protein, Is.EqualTo(19.5m));
        Assert.That(result.Carbohydrates, Is.EqualTo(90m));
        Assert.That(result.Fat, Is.EqualTo(10.5m));
        Assert.That(result.Fiber, Is.EqualTo(15m));
    }

    [Test]
    public async Task UpdateAsync_MissingFood_Throws()
    {
        var service = new FoodService(new FakeFoodRepository());

        var request = new UpdateFoodRequest(
            "Oats",
            370m,
            13m,
            60m,
            7m,
            10m);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.UpdateAsync(Guid.NewGuid(), Guid.NewGuid(), request));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Mutations_ByAnotherUser_LeaveFoodUnchanged(bool systemFood)
    {
        var service = new FoodService(new FakeFoodRepository());
        FoodResponse created = await service.CreateAsync(CreateOatsRequest(), systemFood ? null : Guid.NewGuid());
        Guid otherUser = Guid.NewGuid();
        var request = new UpdateFoodRequest("Changed", 1m, 1m, 1m, 1m, 1m, "Changed brand");

        await Assert.ThrowsAsync<FoodAccessDeniedException>(() => service.UpdateAsync(created.Id, otherUser, request));
        await Assert.ThrowsAsync<FoodAccessDeniedException>(() => service.DeleteAsync(created.Id, otherUser));

        FoodResponse? stored = await service.GetByIdAsync(created.Id);
        Assert.That(stored, Is.EqualTo(created));
        Assert.That(await service.CalculateNutritionAsync(created.Id, 100m),
            Has.Property(nameof(NutritionValues.Calories)).EqualTo(370m));
    }

    [Test]
    public async Task Update_ByOwner_CanSetAndRemoveBrand()
    {
        var service = new FoodService(new FakeFoodRepository());
        Guid owner = Guid.NewGuid();
        FoodResponse created = await service.CreateAsync(CreateOatsRequest(), owner);
        var request = new UpdateFoodRequest("Oats", 370m, 13m, 60m, 7m, 10m, "Brand");

        Assert.That((await service.UpdateAsync(created.Id, owner, request)).Brand, Is.EqualTo("Brand"));
        Assert.That((await service.UpdateAsync(created.Id, owner, request with { Brand = null })).Brand, Is.Null);
    }

    private sealed class FakeFoodRepository : IFoodRepository
    {
        private readonly Dictionary<Guid, Food> _foods = [];

        public Task<Food?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            _foods.TryGetValue(id, out Food? food);

            return Task.FromResult(food);
        }

        public Task<IReadOnlyList<Food>> SearchAsync(
            string? searchTerm,
            CancellationToken cancellationToken = default)
        {
            IEnumerable<Food> matches = _foods.Values;

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                string term = searchTerm.Trim();

                matches = matches.Where(food =>
                    food.Name.Contains(
                        term,
                        StringComparison.OrdinalIgnoreCase));
            }

            IReadOnlyList<Food> result = matches
                .OrderBy(food => food.Name)
                .ToList();

            return Task.FromResult(result);
        }

        public Task AddAsync(
            Food food,
            CancellationToken cancellationToken = default)
        {
            _foods.Add(food.Id, food);

            return Task.CompletedTask;
        }

        public Task UpdateAsync(
            Food food,
            CancellationToken cancellationToken = default)
        {
            _foods[food.Id] = food;

            return Task.CompletedTask;
        }

        public Task DeleteAsync(
            Food food,
            CancellationToken cancellationToken = default)
        {
            _foods.Remove(food.Id);

            return Task.CompletedTask;
        }
    }
}

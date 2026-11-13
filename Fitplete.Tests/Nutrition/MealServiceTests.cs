using Fitplete.Application.Nutrition.Interfaces;
using Fitplete.Application.Nutrition.Meals.DTOs;
using Fitplete.Application.Nutrition.Meals.Interfaces;
using Fitplete.Application.Nutrition.Meals.Services;
using Fitplete.Domain.Nutrition;
using Fitplete.Domain.Nutrition.Meals;
using NUnit.Framework;

namespace Fitplete.Tests.Nutrition;

[TestFixture]
public sealed class MealServiceTests
{
    [Test]
    public async Task CreateAsync_Food_CreatesDiaryEntryWithSnapshot()
    {
        TestContext context = CreateContext();
        Guid userId = Guid.NewGuid();
        Food oats = CreateOats();
        await context.Foods.AddAsync(oats);

        MealEntryResponse result = await context.Service.CreateAsync(
            userId,
            new CreateMealEntryRequest(
                new DateOnly(2026, 11, 12),
                MealType.Breakfast,
                MealItemType.Food,
                oats.Id,
                150m));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsConsumed, Is.False);
            Assert.That(result.Nutrition.Calories, Is.EqualTo(555m));
            Assert.That(result.Nutrition.Protein, Is.EqualTo(19.5m));
            Assert.That(result.NameSnapshot, Is.EqualTo("Oats"));
        });
    }

    [Test]
    public async Task CreateAsync_Recipe_UsesRecipeSnapshotPerPortion()
    {
        TestContext context = CreateContext();
        Guid userId = Guid.NewGuid();
        Food oats = CreateOats();
        var recipe = new Recipe("Oatmeal", 2);
        recipe.AddIngredient(oats, 100m);
        await context.Recipes.AddAsync(recipe);

        MealEntryResponse result = await context.Service.CreateAsync(
            userId,
            new CreateMealEntryRequest(
                new DateOnly(2026, 11, 12),
                MealType.Dinner,
                MealItemType.Recipe,
                recipe.Id,
                1.5m,
                true));

        Assert.That(result.ItemType, Is.EqualTo(MealItemType.Recipe));
        Assert.That(result.Nutrition.Calories, Is.EqualTo(277.5m));
        Assert.That(result.IsConsumed, Is.True);
    }

    [Test]
    public async Task ExistingMeal_FoodChanges_DoesNotChangeNutrition()
    {
        TestContext context = CreateContext();
        Guid userId = Guid.NewGuid();
        Food oats = CreateOats();
        await context.Foods.AddAsync(oats);

        MealEntryResponse created = await context.Service.CreateAsync(
            userId,
            new CreateMealEntryRequest(
                new DateOnly(2026, 11, 12),
                MealType.Breakfast,
                MealItemType.Food,
                oats.Id,
                100m));

        oats.Update("Updated oats", 500m, 22m, 60m, 7m, 10m);
        MealEntryResponse? after = await context.Service.GetByIdAsync(userId, created.Id);

        Assert.That(after!.Nutrition.Calories, Is.EqualTo(370m));
        Assert.That(after.NameSnapshot, Is.EqualTo("Oats"));
    }

    [Test]
    public async Task ExistingMeal_RecipeChanges_DoesNotChangeNutrition()
    {
        TestContext context = CreateContext();
        Guid userId = Guid.NewGuid();
        Food oats = CreateOats();
        var recipe = new Recipe("Oatmeal", 2);
        recipe.AddIngredient(oats, 100m);
        await context.Recipes.AddAsync(recipe);

        MealEntryResponse created = await context.Service.CreateAsync(
            userId,
            new CreateMealEntryRequest(
                new DateOnly(2026, 11, 12),
                MealType.Lunch,
                MealItemType.Recipe,
                recipe.Id,
                1m));

        recipe.UpdateDetails("New recipe name", 1);
        recipe.ChangeIngredientAmount(oats.Id, 200m);
        MealEntryResponse? after = await context.Service.GetByIdAsync(userId, created.Id);

        Assert.That(after!.Nutrition.Calories, Is.EqualTo(185m));
        Assert.That(after.NameSnapshot, Is.EqualTo("Oatmeal"));
    }

    [Test]
    public async Task GetDayAsync_TotalCountsAllDiaryEntries()
    {
        TestContext context = CreateContext();
        Guid userId = Guid.NewGuid();
        DateOnly date = new(2026, 11, 12);
        Food oats = CreateOats();
        await context.Foods.AddAsync(oats);

        await context.Service.CreateAsync(
            userId,
            new CreateMealEntryRequest(
                date, MealType.Breakfast, MealItemType.Food,
                oats.Id, 100m, true));

        await context.Service.CreateAsync(
            userId,
            new CreateMealEntryRequest(
                date, MealType.Lunch, MealItemType.Food,
                oats.Id, 200m, false));

        MealDayResponse day = await context.Service.GetDayAsync(userId, date);

        Assert.Multiple(() =>
        {
            Assert.That(day.Entries, Has.Count.EqualTo(2));
            Assert.That(day.TotalNutrition.Calories, Is.EqualTo(1110m));
            Assert.That(day.ConsumedNutrition.Calories, Is.EqualTo(370m));
            Assert.That(day.PlannedNutrition.Calories, Is.EqualTo(740m));
        });
    }

    [Test]
    public async Task GetDayAsync_AnotherUser_CannotSeeEntries()
    {
        TestContext context = CreateContext();
        Guid ownerId = Guid.NewGuid();
        Guid otherId = Guid.NewGuid();
        DateOnly date = new(2026, 11, 12);
        Food oats = CreateOats();
        await context.Foods.AddAsync(oats);

        MealEntryResponse created = await context.Service.CreateAsync(
            ownerId,
            new CreateMealEntryRequest(
                date, MealType.Breakfast, MealItemType.Food,
                oats.Id, 100m));

        MealDayResponse otherDay = await context.Service.GetDayAsync(otherId, date);
        MealEntryResponse? otherItem = await context.Service.GetByIdAsync(otherId, created.Id);

        Assert.That(otherDay.Entries, Is.Empty);
        Assert.That(otherItem, Is.Null);
    }

    [Test]
    public async Task UpdateAsync_AnotherUser_ThrowsNotFound()
    {
        TestContext context = CreateContext();
        Guid ownerId = Guid.NewGuid();
        Guid otherId = Guid.NewGuid();
        DateOnly date = new(2026, 11, 12);
        Food oats = CreateOats();
        await context.Foods.AddAsync(oats);

        MealEntryResponse created = await context.Service.CreateAsync(
            ownerId,
            new CreateMealEntryRequest(
                date, MealType.Breakfast, MealItemType.Food,
                oats.Id, 100m));

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            context.Service.UpdateAsync(
                otherId,
                created.Id,
                new UpdateMealEntryRequest(date, MealType.Dinner, 200m, true)));
    }

    [Test]
    public async Task UpdateAsync_ChangesAmountAndStatus_ButKeepsSnapshot()
    {
        TestContext context = CreateContext();
        Guid userId = Guid.NewGuid();
        DateOnly date = new(2026, 11, 12);
        Food oats = CreateOats();
        await context.Foods.AddAsync(oats);

        MealEntryResponse created = await context.Service.CreateAsync(
            userId,
            new CreateMealEntryRequest(
                date, MealType.Breakfast, MealItemType.Food,
                oats.Id, 100m));

        oats.Update("Changed oats", 500m, 22m, 60m, 7m, 10m);

        MealEntryResponse result = await context.Service.UpdateAsync(
            userId,
            created.Id,
            new UpdateMealEntryRequest(date, MealType.Snack, 200m, true));

        Assert.Multiple(() =>
        {
            Assert.That(result.Nutrition.Calories, Is.EqualTo(740m));
            Assert.That(result.MealType, Is.EqualTo(MealType.Snack));
            Assert.That(result.IsConsumed, Is.True);
            Assert.That(result.NameSnapshot, Is.EqualTo("Oats"));
        });
    }

    [Test]
    public async Task DeleteAsync_AnotherUser_ThrowsNotFound()
    {
        TestContext context = CreateContext();
        Guid userId = Guid.NewGuid();
        Guid otherId = Guid.NewGuid();
        Food oats = CreateOats();
        await context.Foods.AddAsync(oats);

        MealEntryResponse created = await context.Service.CreateAsync(
            userId,
            new CreateMealEntryRequest(
                new DateOnly(2026, 11, 12),
                MealType.Breakfast, MealItemType.Food,
                oats.Id, 100m));

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            context.Service.DeleteAsync(otherId, created.Id));
    }

    [Test]
    public async Task GetRangeAsync_RejectsExcessiveRange()
    {
        TestContext context = CreateContext();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            context.Service.GetRangeAsync(
                Guid.NewGuid(),
                new DateOnly(2026, 1, 1),
                new DateOnly(2026, 6, 1)));
    }

    [Test]
    public async Task CreateAsync_RecipeWithNoIngredients_Throws()
    {
        TestContext context = CreateContext();
        var recipe = new Recipe("Empty", 1);
        await context.Recipes.AddAsync(recipe);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            context.Service.CreateAsync(
                Guid.NewGuid(),
                new CreateMealEntryRequest(
                    new DateOnly(2026, 11, 12),
                    MealType.Dinner,
                    MealItemType.Recipe,
                    recipe.Id,
                    1m)));
    }

    [Test]
    public async Task CreateRecipe_RoundsSnapshotOnceToDatabasePrecision()
    {
        var context = CreateContext();
        var oats = CreateOats();
        var recipe = new Recipe("Three portions", 3);
        recipe.AddIngredient(oats, 100m);
        await context.Recipes.AddAsync(recipe);
        Guid user = Guid.NewGuid();
        var created = await context.Service.CreateAsync(user, new CreateMealEntryRequest(
            new DateOnly(2026, 11, 12), MealType.Dinner, MealItemType.Recipe, recipe.Id, 1.5m));

        Assert.That(created.Nutrition, Is.EqualTo(new NutritionValues(
            184.9999995m, 6.4999995m, 30m, 3.4999995m, 4.9999995m)));
        var stored = await context.Entries.GetByIdForUserAsync(created.Id, user);
        Assert.That(stored!.CaloriesPerUnit, Is.EqualTo(123.333333m));
        Assert.That(stored.ProteinPerUnit, Is.EqualTo(4.333333m));
    }

    [Test]
    public async Task ExcessAmountPrecision_IsRejectedOnCreateAndUpdate()
    {
        var context = CreateContext();
        var food = CreateOats();
        await context.Foods.AddAsync(food);
        Guid user = Guid.NewGuid();
        DateOnly date = new(2026, 11, 12);
        await Assert.ThrowsAsync<ArgumentException>(() => context.Service.CreateAsync(user,
            new CreateMealEntryRequest(date, MealType.Breakfast, MealItemType.Food, food.Id, 1.0001m)));
        var created = await context.Service.CreateAsync(user,
            new CreateMealEntryRequest(date, MealType.Breakfast, MealItemType.Food, food.Id, 1.001m));
        await Assert.ThrowsAsync<ArgumentException>(() => context.Service.UpdateAsync(user, created.Id,
            new UpdateMealEntryRequest(date, MealType.Breakfast, 2.0001m, true)));
        var reloaded = await context.Service.GetByIdAsync(user, created.Id);
        Assert.That(reloaded!.Amount, Is.EqualTo(1.001m));
        Assert.That(reloaded.IsConsumed, Is.False);
    }

    [Test]
    public async Task InvalidUpdateDateOrCategory_DoesNotPartiallyChangeTrackedEntry()
    {
        var context = CreateContext();
        var food = CreateOats();
        await context.Foods.AddAsync(food);
        Guid user = Guid.NewGuid();
        DateOnly date = new(2026, 11, 12);
        var created = await context.Service.CreateAsync(user,
            new CreateMealEntryRequest(date, MealType.Breakfast, MealItemType.Food, food.Id, 100m));
        await Assert.ThrowsAsync<ArgumentException>(() => context.Service.UpdateAsync(user, created.Id,
            new UpdateMealEntryRequest(default, MealType.Lunch, 150m, true)));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => context.Service.UpdateAsync(user, created.Id,
            new UpdateMealEntryRequest(date.AddDays(1), (MealType)0, 150m, true)));
        var loaded = await context.Service.GetByIdAsync(user, created.Id);
        Assert.That(loaded, Is.EqualTo(created));
    }

    [Test]
    public async Task Range_EnforcesInclusive93DayLimitAndUserIsolation()
    {
        var context = CreateContext();
        var food = CreateOats();
        await context.Foods.AddAsync(food);
        Guid user = Guid.NewGuid();
        DateOnly from = new(2026, 11, 1);
        await context.Service.CreateAsync(user,
            new CreateMealEntryRequest(from.AddDays(92), MealType.Breakfast, MealItemType.Food, food.Id, 100m));
        await context.Service.CreateAsync(Guid.NewGuid(),
            new CreateMealEntryRequest(from, MealType.Lunch, MealItemType.Food, food.Id, 200m));
        Assert.That(await context.Service.GetRangeAsync(user, from, from.AddDays(92)), Has.Count.EqualTo(1));
        await Assert.ThrowsAsync<ArgumentException>(() => context.Service.GetRangeAsync(user, from, from.AddDays(93)));
        await Assert.ThrowsAsync<ArgumentException>(() => context.Service.GetRangeAsync(user, from.AddDays(1), from));
    }

    private static TestContext CreateContext()
    {
        var entries = new FakeMealRepository();
        var foods = new FakeFoodRepository();
        var recipes = new FakeRecipeRepository();
        var service = new MealService(entries, foods, recipes);

        return new TestContext(service, entries, foods, recipes);
    }

    private static Food CreateOats()
    {
        return new Food("Oats", 370m, 13m, 60m, 7m, 10m);
    }

    private sealed record TestContext(
        MealService Service,
        FakeMealRepository Entries,
        FakeFoodRepository Foods,
        FakeRecipeRepository Recipes);

    private sealed class FakeMealRepository : IMealEntryRepository
    {
        private readonly Dictionary<Guid, MealEntry> _entries = [];

        public Task<MealEntry?> GetByIdForUserAsync(
            Guid id, Guid userId, CancellationToken cancellationToken = default)
        {
            _entries.TryGetValue(id, out MealEntry? entry);

            if (entry?.UserId != userId)
            {
                return Task.FromResult<MealEntry?>(null);
            }

            return Task.FromResult<MealEntry?>(entry);
        }

        public Task<IReadOnlyList<MealEntry>> GetForDateAsync(
            Guid userId, DateOnly date, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<MealEntry> matches = _entries.Values
                .Where(entry => entry.UserId == userId && entry.Date == date)
                .ToList();

            return Task.FromResult(matches);
        }

        public Task<IReadOnlyList<MealEntry>> GetForRangeAsync(
            Guid userId, DateOnly from, DateOnly to,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<MealEntry> matches = _entries.Values
                .Where(entry => entry.UserId == userId &&
                    entry.Date >= from && entry.Date <= to)
                .ToList();

            return Task.FromResult(matches);
        }

        public Task AddAsync(
            MealEntry entry, CancellationToken cancellationToken = default)
        {
            _entries.Add(entry.Id, entry);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(
            MealEntry entry, CancellationToken cancellationToken = default)
        {
            _entries[entry.Id] = entry;
            return Task.CompletedTask;
        }

        public Task DeleteAsync(
            MealEntry entry, CancellationToken cancellationToken = default)
        {
            _entries.Remove(entry.Id);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeFoodRepository : IFoodRepository
    {
        private readonly Dictionary<Guid, Food> _foods = [];

        public Task<Food?> GetByIdAsync(
            Guid id, CancellationToken cancellationToken = default)
        {
            _foods.TryGetValue(id, out Food? food);
            return Task.FromResult(food);
        }

        public Task<IReadOnlyList<Food>> SearchAsync(
            string? searchTerm, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Food> foods = _foods.Values.ToList();
            return Task.FromResult(foods);
        }

        public Task AddAsync(Food food, CancellationToken cancellationToken = default)
        {
            _foods.Add(food.Id, food);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Food food, CancellationToken cancellationToken = default)
        {
            _foods[food.Id] = food;
            return Task.CompletedTask;
        }

        public Task DeleteAsync(Food food, CancellationToken cancellationToken = default)
        {
            _foods.Remove(food.Id);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeRecipeRepository : IRecipeRepository
    {
        private readonly Dictionary<Guid, Recipe> _recipes = [];

        public Task<Recipe?> GetByIdAsync(
            Guid id, CancellationToken cancellationToken = default)
        {
            _recipes.TryGetValue(id, out Recipe? recipe);
            return Task.FromResult(recipe);
        }

        public Task<IReadOnlyList<Recipe>> SearchAsync(
            string? searchTerm, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Recipe> recipes = _recipes.Values.ToList();
            return Task.FromResult(recipes);
        }

        public Task AddAsync(Recipe recipe, CancellationToken cancellationToken = default)
        {
            _recipes.Add(recipe.Id, recipe);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Recipe recipe, CancellationToken cancellationToken = default)
        {
            _recipes[recipe.Id] = recipe;
            return Task.CompletedTask;
        }

        public Task DeleteAsync(Recipe recipe, CancellationToken cancellationToken = default)
        {
            _recipes.Remove(recipe.Id);
            return Task.CompletedTask;
        }
    }
}

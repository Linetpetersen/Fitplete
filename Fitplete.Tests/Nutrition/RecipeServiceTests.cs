using Fitplete.Application.Nutrition.DTOs;
using Fitplete.Application.Nutrition.Exceptions;
using Fitplete.Application.Nutrition.Interfaces;
using Fitplete.Application.Nutrition.Services;
using Fitplete.Domain.Nutrition;
using NUnit.Framework;

namespace Fitplete.Tests.Nutrition;

[TestFixture]
public sealed class RecipeServiceTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();

    [Test]
    public async Task CreateAsync_ValidRequest_SavesRecipe()
    {
        var recipes = new FakeRecipeRepository();
        var service = new RecipeService(recipes, new FakeFoodRepository());
        Guid userId = Guid.NewGuid();

        RecipeResponse response = await service.CreateAsync(
            new CreateRecipeRequest("Oatmeal", 2), userId);

        Assert.That(response.Name, Is.EqualTo("Oatmeal"));
        Assert.That(response.Portions, Is.EqualTo(2));
        Assert.That(response.CreatedByUserId, Is.EqualTo(userId));
        Assert.That(await recipes.GetByIdAsync(response.Id), Is.Not.Null);
    }

    [Test]
    public async Task AddIngredient_UsesNutritionSnapshot()
    {
        var recipes = new FakeRecipeRepository();
        var foods = new FakeFoodRepository();
        var service = new RecipeService(recipes, foods);
        Food oats = new Food("Oats", 370m, 13m, 60m, 7m, 10m);
        await foods.AddAsync(oats);

        RecipeResponse recipe = await service.CreateAsync(new CreateRecipeRequest("Oatmeal", 2), OwnerId);

        RecipeResponse withIngredient = await service.AddIngredientAsync(recipe.Id, new AddRecipeIngredientRequest(oats.Id, 100m), OwnerId);

        oats.Update("New Oats", 400m, 20m, 61m, 8m, 11m);

        RecipeResponse? afterCatalogEdit = await service.GetByIdAsync(recipe.Id);

        Assert.That(withIngredient.TotalNutrition.Calories, Is.EqualTo(370m));
        Assert.That(afterCatalogEdit!.TotalNutrition.Calories, Is.EqualTo(370m));
        Assert.That(afterCatalogEdit.Ingredients[0].FoodNameSnapshot, Is.EqualTo("Oats"));
        Assert.That(afterCatalogEdit.PerPortionNutrition.Protein, Is.EqualTo(6.5m));
    }

    [Test]
    public async Task ChangeGrams_UsesFrozenPer100gValues()
    {
        var recipes = new FakeRecipeRepository();
        var foods = new FakeFoodRepository();
        var service = new RecipeService(recipes, foods);
        Food food = new Food("Rice", 360m, 7m, 80m, 1m, 1m);
        await foods.AddAsync(food);

        RecipeResponse recipe = await service.CreateAsync(new CreateRecipeRequest("Rice bowl", 2), OwnerId);
        await service.AddIngredientAsync(recipe.Id, new AddRecipeIngredientRequest(food.Id, 100m), OwnerId);

        food.Update("Rice revised", 400m, 8m, 80m, 1m, 1m);

        RecipeResponse updated = await service.UpdateIngredientAsync(recipe.Id, food.Id, new UpdateRecipeIngredientRequest(150m), OwnerId);

        Assert.That(updated.TotalNutrition.Calories, Is.EqualTo(540m));
        Assert.That(updated.PerPortionNutrition.Calories, Is.EqualTo(270m));
    }

    [Test]
    public async Task RemoveIngredient_UpdatesTotals()
    {
        var recipes = new FakeRecipeRepository();
        var foods = new FakeFoodRepository();
        var service = new RecipeService(recipes, foods);
        Food oats = new Food("Oats", 370m, 13m, 60m, 7m, 10m);
        await foods.AddAsync(oats);

        RecipeResponse recipe = await service.CreateAsync(new CreateRecipeRequest("Oatmeal", 2), OwnerId);
        await service.AddIngredientAsync(recipe.Id, new AddRecipeIngredientRequest(oats.Id, 100m), OwnerId);

        RecipeResponse result = await service.RemoveIngredientAsync(recipe.Id, oats.Id, OwnerId);

        Assert.That(result.Ingredients, Is.Empty);
        Assert.That(result.TotalNutrition.Calories, Is.Zero);
    }

    [Test]
    public async Task AddIngredient_DuplicateFood_Throws()
    {
        var recipes = new FakeRecipeRepository();
        var foods = new FakeFoodRepository();
        var service = new RecipeService(recipes, foods);
        Food oats = new Food("Oats", 370m, 13m, 60m, 7m, 10m);
        await foods.AddAsync(oats);

        RecipeResponse recipe = await service.CreateAsync(new CreateRecipeRequest("Oatmeal", 2), OwnerId);
        await service.AddIngredientAsync(recipe.Id, new AddRecipeIngredientRequest(oats.Id, 100m), OwnerId);

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await service.AddIngredientAsync(recipe.Id, new AddRecipeIngredientRequest(oats.Id, 50m), OwnerId);
        });
    }

    [Test]
    public async Task AddIngredient_UnknownFood_Throws()
    {
        var service = new RecipeService(new FakeRecipeRepository(), new FakeFoodRepository());
        RecipeResponse recipe = await service.CreateAsync(new CreateRecipeRequest("Oatmeal", 2), OwnerId);

        await Assert.ThrowsAsync<KeyNotFoundException>(async () =>
        {
            await service.AddIngredientAsync(recipe.Id, new AddRecipeIngredientRequest(Guid.NewGuid(), 50m), OwnerId);
        });
    }

    [Test]
    public async Task DeleteAsync_ExistingRecipe_RemovesRecipe()
    {
        var service = new RecipeService(new FakeRecipeRepository(), new FakeFoodRepository());
        RecipeResponse recipe = await service.CreateAsync(new CreateRecipeRequest("Oatmeal", 2), OwnerId);

        await service.DeleteAsync(recipe.Id, OwnerId);

        RecipeResponse? result = await service.GetByIdAsync(recipe.Id);
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task ExistingRecipe_AfterFoodDeletion_CanBeReadRePortionedAndResizedWithoutCatalogReads()
    {
        var foods = new FakeFoodRepository();
        var service = new RecipeService(new FakeRecipeRepository(), foods);
        var oats = new Food("Oats", 370m, 13m, 60m, 7m, 10m);
        await foods.AddAsync(oats);
        var created = await service.CreateAsync(new CreateRecipeRequest("Oatmeal", 2), OwnerId);
        await service.AddIngredientAsync(created.Id, new AddRecipeIngredientRequest(oats.Id, 100m), OwnerId);
        await foods.DeleteAsync(oats);
        int reads = foods.Reads;

        var resized = await service.UpdateIngredientAsync(created.Id, oats.Id, new UpdateRecipeIngredientRequest(150m), OwnerId);
        var updated = await service.UpdateAsync(created.Id, new UpdateRecipeRequest("New title", 3), OwnerId);
        var loaded = await service.GetByIdAsync(created.Id);
        var searched = await service.SearchAsync("  New title  ");

        Assert.That(foods.Reads, Is.EqualTo(reads));
        Assert.That(resized.TotalNutrition, Is.EqualTo(new NutritionValues(555m, 19.5m, 90m, 10.5m, 15m)));
        Assert.That(updated.PerPortionNutrition, Is.EqualTo(new NutritionValues(185m, 6.5m, 30m, 3.5m, 5m)));
        Assert.That(loaded!.Ingredients.Single().FoodNameSnapshot, Is.EqualTo("Oats"));
        Assert.That(searched.Single().Id, Is.EqualTo(created.Id));
    }

    [Test]
    public async Task Ingredient_ExcessDecimalPlaces_IsRejectedRatherThanRoundedBySql()
    {
        var foods = new FakeFoodRepository();
        var service = new RecipeService(new FakeRecipeRepository(), foods);
        var oats = new Food("Oats", 370m, 13m, 60m, 7m, 10m);
        await foods.AddAsync(oats);
        var recipe = await service.CreateAsync(new CreateRecipeRequest("Oatmeal", 2), OwnerId);

        await Assert.ThrowsAsync<ArgumentException>(() => service.AddIngredientAsync(recipe.Id, new AddRecipeIngredientRequest(oats.Id, 1.0001m), OwnerId));
        await service.AddIngredientAsync(recipe.Id, new AddRecipeIngredientRequest(oats.Id, 1.001m), OwnerId);
        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateIngredientAsync(recipe.Id, oats.Id, new UpdateRecipeIngredientRequest(2.0001m), OwnerId));

        var reloaded = await service.GetByIdAsync(recipe.Id);
        Assert.That(reloaded!.Ingredients.Single().Grams, Is.EqualTo(1.001m));
    }

    [Test]
    public async Task MissingRecipe_MutationsThrowAndLookupReturnsNull()
    {
        var service = new RecipeService(new FakeRecipeRepository(), new FakeFoodRepository());
        Guid id = Guid.NewGuid();
        Guid foodId = Guid.NewGuid();

        Assert.That(await service.GetByIdAsync(id), Is.Null);
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.UpdateAsync(id, new UpdateRecipeRequest("Name", 1), OwnerId));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.DeleteAsync(id, OwnerId));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.AddIngredientAsync(id, new AddRecipeIngredientRequest(foodId, 100m), OwnerId));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.UpdateIngredientAsync(id, foodId, new UpdateRecipeIngredientRequest(100m), OwnerId));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.RemoveIngredientAsync(id, foodId, OwnerId));
    }

    [Test]
    public async Task OtherUser_CannotModifyOrDeleteRecipeThroughAnyLegacyMethod()
    {
        var foods = new FakeFoodRepository();
        var service = new RecipeService(new FakeRecipeRepository(), foods);
        var oats = new Food("Oats", 370m, 13m, 60m, 7m, 10m);
        await foods.AddAsync(oats);
        RecipeResponse created = await service.CreateAsync(new CreateRecipeRequest("Owned", 2), OwnerId);
        Guid otherUser = Guid.NewGuid();

        await Assert.ThrowsAsync<RecipeAccessDeniedException>(() => service.UpdateAsync(
            created.Id, new UpdateRecipeRequest("Hijacked", 3), otherUser));
        await Assert.ThrowsAsync<RecipeAccessDeniedException>(() => service.DeleteAsync(created.Id, otherUser));
        await Assert.ThrowsAsync<RecipeAccessDeniedException>(() => service.AddIngredientAsync(
            created.Id, new AddRecipeIngredientRequest(oats.Id, 100m), otherUser));
        await Assert.ThrowsAsync<RecipeAccessDeniedException>(() => service.UpdateIngredientAsync(
            created.Id, oats.Id, new UpdateRecipeIngredientRequest(100m), otherUser));
        await Assert.ThrowsAsync<RecipeAccessDeniedException>(() => service.RemoveIngredientAsync(
            created.Id, oats.Id, otherUser));
        await Assert.ThrowsAsync<RecipeAccessDeniedException>(() => service.UpdateCompleteAsync(
            created.Id, new SaveCompleteRecipeRequest("Changed", 2, [new RecipeIngredientInput(oats.Id, 100m)]), otherUser));

        RecipeResponse? reloaded = await service.GetByIdAsync(created.Id);
        Assert.That(reloaded!.Name, Is.EqualTo("Owned"));
        Assert.That(reloaded.Ingredients, Is.Empty);
    }

    [Test]
    public async Task CreateComplete_MissingFood_PersistsNothing()
    {
        var recipes = new FakeRecipeRepository();
        var foods = new FakeFoodRepository();
        var service = new RecipeService(recipes, foods);
        var oats = new Food("Oats", 370m, 13m, 60m, 7m, 10m);
        await foods.AddAsync(oats);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.CreateCompleteAsync(
            new SaveCompleteRecipeRequest("Failed", 2,
            [new RecipeIngredientInput(oats.Id, 100m), new RecipeIngredientInput(Guid.NewGuid(), 100m)]), OwnerId));
        Assert.That(recipes.Count, Is.Zero);
    }

    [Test]
    public async Task UpdateComplete_MissingFood_DoesNotMutateExistingRecipe()
    {
        var recipes = new FakeRecipeRepository();
        var foods = new FakeFoodRepository();
        var service = new RecipeService(recipes, foods);
        var oats = new Food("Oats", 370m, 13m, 60m, 7m, 10m);
        await foods.AddAsync(oats);
        RecipeResponse created = await service.CreateCompleteAsync(
            new SaveCompleteRecipeRequest("Original", 2, [new RecipeIngredientInput(oats.Id, 100m)]), OwnerId);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.UpdateCompleteAsync(
            created.Id, new SaveCompleteRecipeRequest("Changed", 3,
            [new RecipeIngredientInput(oats.Id, 150m), new RecipeIngredientInput(Guid.NewGuid(), 100m)]), OwnerId));

        RecipeResponse? reloaded = await service.GetByIdAsync(created.Id);
        Assert.That(reloaded!.Name, Is.EqualTo("Original"));
        Assert.That(reloaded.Portions, Is.EqualTo(2));
        Assert.That(reloaded.Ingredients.Single().Grams, Is.EqualTo(100m));
    }

    [Test]
    public async Task UpdateComplete_ExistingIngredient_KeepsOriginalSnapshot()
    {
        var foods = new FakeFoodRepository();
        var service = new RecipeService(new FakeRecipeRepository(), foods);
        var oats = new Food("Oats", 370m, 13m, 60m, 7m, 10m);
        await foods.AddAsync(oats);
        RecipeResponse created = await service.CreateCompleteAsync(
            new SaveCompleteRecipeRequest("Original", 2, [new RecipeIngredientInput(oats.Id, 100m)]), OwnerId);
        oats.Update("New Oats", 400m, 20m, 60m, 7m, 10m);

        RecipeResponse updated = await service.UpdateCompleteAsync(created.Id,
            new SaveCompleteRecipeRequest("Edited", 3, [new RecipeIngredientInput(oats.Id, 150m)]), OwnerId);
        Assert.That(updated.TotalNutrition.Calories, Is.EqualTo(555m));
        Assert.That(updated.Ingredients.Single().FoodNameSnapshot, Is.EqualTo("Oats"));
    }

    [Test]
    public async Task Search_EmptyOrSingleLetter_DoesNotQueryRepository()
    {
        var recipes = new FakeRecipeRepository();
        var service = new RecipeService(recipes, new FakeFoodRepository());
        Assert.That(await service.SearchAsync(null), Is.Empty);
        Assert.That(await service.SearchAsync("x"), Is.Empty);
        Assert.That(recipes.SearchCalls, Is.Zero);
    }

    [TestCase("empty")]
    [TestCase("null-list")]
    [TestCase("null-item")]
    [TestCase("duplicate")]
    [TestCase("empty-id")]
    [TestCase("zero-grams")]
    [TestCase("fractional-grams")]
    [TestCase("too-many")]
    public async Task Complete_InvalidIngredientList_PersistsNothing(string kind)
    {
        var recipes = new FakeRecipeRepository();
        var foods = new FakeFoodRepository();
        var food = new Food("Oats", 370m, 13m, 60m, 7m, 10m);
        await foods.AddAsync(food);
        IReadOnlyList<RecipeIngredientInput> inputs = kind switch
        {
            "empty" => [],
            "null-list" => null!,
            "null-item" => [null!],
            "duplicate" => [new(food.Id, 100m), new(food.Id, 50m)],
            "empty-id" => [new(Guid.Empty, 100m)],
            "zero-grams" => [new(food.Id, 0m)],
            "fractional-grams" => [new(food.Id, 1.0001m)],
            _ => Enumerable.Range(0, 201).Select(_ => new RecipeIngredientInput(Guid.NewGuid(), 100m)).ToList()
        };
        var service = new RecipeService(recipes, foods);

        await Assert.CatchAsync<ArgumentException>(() => service.CreateCompleteAsync(
            new SaveCompleteRecipeRequest("Invalid", 2, inputs), OwnerId));
        Assert.That(recipes.Count, Is.Zero);
    }

    [Test]
    public async Task OwnerlessRecipe_CannotBeUpdatedOrDeleted()
    {
        var recipes = new FakeRecipeRepository();
        var foods = new FakeFoodRepository();
        var food = new Food("Oats", 370m, 13m, 60m, 7m, 10m);
        await foods.AddAsync(food);
        var recipe = new Recipe("System recipe", 2);
        recipe.AddIngredient(food, 100m);
        await recipes.AddAsync(recipe);
        var service = new RecipeService(recipes, foods);

        await Assert.ThrowsAsync<RecipeAccessDeniedException>(() => service.UpdateCompleteAsync(recipe.Id,
            new SaveCompleteRecipeRequest("Changed", 3, [new(food.Id, 150m)]), OwnerId));
        await Assert.ThrowsAsync<RecipeAccessDeniedException>(() => service.DeleteAsync(recipe.Id, OwnerId));
        Assert.That((await service.GetByIdAsync(recipe.Id))!.Name, Is.EqualTo("System recipe"));
    }

    private sealed class FakeRecipeRepository : IRecipeRepository
    {
        private readonly Dictionary<Guid, Recipe> _recipes = [];
        public int Count => _recipes.Count;
        public int SearchCalls { get; private set; }

        public Task<Recipe?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            _recipes.TryGetValue(id, out Recipe? recipe);
            return Task.FromResult(recipe);
        }

        public Task<IReadOnlyList<Recipe>> SearchAsync(string? searchTerm, CancellationToken cancellationToken = default)
        {
            SearchCalls++;
            IReadOnlyList<Recipe> recipes = _recipes.Values
                .Where(recipe => string.IsNullOrWhiteSpace(searchTerm) ||
                    recipe.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
                .OrderBy(recipe => recipe.Name)
                .ToList();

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

    private sealed class FakeFoodRepository : IFoodRepository
    {
        private readonly Dictionary<Guid, Food> _foods = [];
        public int Reads { get; private set; }

        public Task<Food?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            Reads++;
            _foods.TryGetValue(id, out Food? food);
            return Task.FromResult(food);
        }

        public Task<IReadOnlyList<Food>> SearchAsync(string? searchTerm, CancellationToken cancellationToken = default)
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
}

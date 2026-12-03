using System.Net;
using Fitplete.Application.Nutrition.MealCatalog;
using Fitplete.Domain.Nutrition;
using Fitplete.Domain.Nutrition.Meals;
using Microsoft.EntityFrameworkCore;

namespace Fitplete.Tests.Integration;

[TestFixture]
public sealed class MealCatalogIntegrationTests : SqlApiTestBase
{
    [Test]
    public async Task Search_FindsNameAndBrandInSharedCatalogAndClampsResultCount()
    {
        var owner = await RegisterAsync();
        var other = await RegisterAsync();
        string prefix = $"Pantry{Guid.NewGuid():N}";
        var namedFood = await AddFoodAsync(owner, prefix + " A food");
        var brandedFood = await AddFoodAsync(other, "A plain can of beans", prefix + " brand");
        var recipe = await AddRecipeAsync(other, prefix + " Z recipe", namedFood.Id);
        string search = "/api/meal-catalog/search?q=" + Uri.EscapeDataString(prefix);

        var matches = await GetAsync<MealCatalogItemResponse[]>(search, owner);
        Assert.That(matches.Select(item => item.Id), Is.EquivalentTo(new[] { namedFood.Id, brandedFood.Id, recipe.Id }));
        Assert.That(matches.Single(item => item.Id == brandedFood.Id).Brand, Is.EqualTo(brandedFood.Brand));
        Assert.That(matches.Single(item => item.Id == recipe.Id).CaloriesPerUnit, Is.EqualTo(100m));

        await using var database = OpenDatabase();
        var extraFoods = Enumerable.Range(1, 25).Select(number =>
            new Food($"{prefix} B {number:D2}", 100m, 4m, 10m, 2m, null, owner.Id)).ToArray();
        database.Foods.AddRange(extraFoods);
        await database.SaveChangesAsync();

        var limited = await GetAsync<MealCatalogItemResponse[]>(search + "&take=100", owner);
        Guid[] expectedIds = [brandedFood.Id, namedFood.Id, .. extraFoods.Take(23).Select(food => food.Id)];
        Assert.That(limited.Select(item => item.Id), Is.EqualTo(expectedIds));

        using var tooShort = await SendAsync(HttpMethod.Get, "/api/meal-catalog/search?q=a", accessToken: owner.AccessToken);
        Assert.That(tooShort.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task MyFoodsAndRecipes_StayPrivateToTheirOwnerAndPaginateWithoutDuplicates()
    {
        var owner = await RegisterAsync();
        var other = await RegisterAsync();
        await using var database = OpenDatabase();
        var foods = Enumerable.Range(1, 26).Select(number =>
            new Food($"Own pantry item {number:D2}", 100m, 4m, 10m, 2m, null, owner.Id)).ToArray();
        database.Foods.AddRange(foods);
        await database.SaveChangesAsync();

        var otherFood = await AddFoodAsync(other, "Other account pantry item");
        var firstRecipe = await AddRecipeAsync(owner, "A recipe", foods[0].Id);
        var secondRecipe = await AddRecipeAsync(owner, "B recipe", foods[1].Id);
        var otherRecipe = await AddRecipeAsync(other, "Other account recipe", otherFood.Id);

        var firstPage = await GetAsync<MealCatalogItemResponse[]>("/api/meal-catalog/my-foods?take=25", owner);
        var secondPage = await GetAsync<MealCatalogItemResponse[]>("/api/meal-catalog/my-foods?skip=25&take=25", owner);
        Assert.That(firstPage.Select(item => item.Id), Is.EqualTo(foods.Take(25).Select(food => food.Id)));
        Assert.That(secondPage.Select(item => item.Id), Is.EqualTo(new[] { foods[25].Id }));

        var otherFoods = await GetAsync<MealCatalogItemResponse[]>("/api/meal-catalog/my-foods", other);
        Assert.That(otherFoods.Select(item => item.Id), Is.EqualTo(new[] { otherFood.Id }));

        var firstRecipePage = await GetAsync<MealCatalogItemResponse[]>("/api/meal-catalog/my-recipes?take=1", owner);
        var secondRecipePage = await GetAsync<MealCatalogItemResponse[]>("/api/meal-catalog/my-recipes?skip=1&take=1", owner);
        var endOfRecipes = await GetAsync<MealCatalogItemResponse[]>("/api/meal-catalog/my-recipes?skip=2&take=1", owner);
        var otherRecipes = await GetAsync<MealCatalogItemResponse[]>("/api/meal-catalog/my-recipes", other);
        Assert.That(firstRecipePage.Select(item => item.Id), Is.EqualTo(new[] { firstRecipe.Id }));
        Assert.That(secondRecipePage.Select(item => item.Id), Is.EqualTo(new[] { secondRecipe.Id }));
        Assert.That(endOfRecipes, Is.Empty);
        Assert.That(otherRecipes.Select(item => item.Id), Is.EqualTo(new[] { otherRecipe.Id }));
    }

    [Test]
    public async Task Recent_DeduplicatesByLatestAdditionAndSkipsMissingSourcesBeforeLimiting()
    {
        var owner = await RegisterAsync();
        var other = await RegisterAsync();
        var repeatedFood = await AddFoodAsync(owner, "Repeated food", "Pantry");
        var recipe = await AddRecipeAsync(owner, "Recent recipe", repeatedFood.Id);
        var deletedFood = await AddFoodAsync(owner, "Deleted catalog food");
        var otherFood = await AddFoodAsync(other, "Other account food");
        var date = new DateOnly(2025, 6, 12);
        var oldest = await AddMealAsync(owner, date, MealItemType.Food, repeatedFood.Id);
        var recipeMeal = await AddMealAsync(owner, date, MealItemType.Recipe, recipe.Id);
        var newestRepeat = await AddMealAsync(owner, date, MealItemType.Food, repeatedFood.Id);
        var soonMissing = await AddMealAsync(owner, date, MealItemType.Food, deletedFood.Id);
        var otherMeal = await AddMealAsync(other, date, MealItemType.Food, otherFood.Id);

        // Fix insertion times so ordering is independent of request duration and clock resolution.
        await using var database = OpenDatabase();
        var origin = new DateTime(2025, 6, 12, 12, 0, 0, DateTimeKind.Utc);
        Guid[] inOrder = [oldest.Id, recipeMeal.Id, newestRepeat.Id, soonMissing.Id, otherMeal.Id];
        for (int index = 0; index < inOrder.Length; index++)
        {
            Guid mealId = inOrder[index];
            DateTime addedAt = origin.AddMinutes(index);
            await database.MealEntries.Where(entry => entry.Id == mealId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(entry => entry.CreatedAtUtc, addedAt));
        }

        using var deleted = await SendAsync(HttpMethod.Delete, $"/api/foods/{deletedFood.Id}", accessToken: owner.AccessToken);
        Assert.That(deleted.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(await database.MealEntries.AnyAsync(entry => entry.Id == soonMissing.Id), Is.True,
            "The historical meal must still exist after deleting its catalog entry.");

        var results = await GetAsync<MealCatalogItemResponse[]>("/api/meal-catalog/recent?take=2", owner);
        Assert.That(results.Select(item => (item.ItemType, item.Id)),
            Is.EqualTo(new[] { (MealItemType.Food, repeatedFood.Id), (MealItemType.Recipe, recipe.Id) }));
        Assert.That(results[0].Brand, Is.EqualTo("Pantry"));

        var fullRecent = await GetAsync<MealCatalogItemResponse[]>("/api/meal-catalog/recent", owner);
        var otherRecent = await GetAsync<MealCatalogItemResponse[]>("/api/meal-catalog/recent", other);
        Assert.That(fullRecent.Select(item => item.Id), Is.EqualTo(new[] { repeatedFood.Id, recipe.Id }));
        Assert.That(otherRecent.Select(item => item.Id), Is.EqualTo(new[] { otherFood.Id }));
    }
}

using Fitplete.Domain.Nutrition;
using Fitplete.Domain.Nutrition.Meals;

namespace Fitplete.Tests.Nutrition;

[TestFixture]
public sealed class OptionalFiberTests
{
    [Test]
    public void MissingFiber_RemainsUnknownOnFood_ButContributesZeroToNutrition()
    {
        var food = new Food("Rice", 355m, 9m, 77m, 1m, null);

        Assert.That(food.FiberPer100g, Is.Null);
        Assert.That(food.CalculateNutrition(150m).Fiber, Is.Zero);
        Assert.That(food.CalculateNutrition(150m).Calories, Is.EqualTo(532.5m));
    }

    [Test]
    public void Recipe_SumsOnlyKnownFiber_AndKeepsUnknownSnapshotAfterCatalogChanges()
    {
        var rice = new Food("Rice", 355m, 9m, 77m, 1m, null);
        var oats = new Food("Oats", 363m, 13m, 58m, 6.5m, 10m);
        var recipe = new Recipe("Rice and oats", 2);
        recipe.AddIngredient(rice, 100m);
        recipe.AddIngredient(oats, 50m);
        rice.Update("Rice", 355m, 9m, 77m, 1m, 3m);

        Assert.That(recipe.Ingredients.Single(x => x.FoodId == rice.Id).FiberPer100g, Is.Null);
        Assert.That(recipe.CalculateTotalNutrition().Fiber, Is.EqualTo(5m));
        Assert.That(recipe.CalculatePerPortionNutrition().Fiber, Is.EqualTo(2.5m));
    }

    [Test]
    public void Meal_UsesZeroContribution_AndPreservesSnapshotWhenFoodIsUpdated()
    {
        var rice = new Food("Rice", 355m, 9m, 77m, 1m, null);
        var meal = MealEntry.CreateForFood(Guid.NewGuid(), new DateOnly(2026, 11, 20), MealType.Dinner, rice, 200m);
        rice.Update("Rice", 355m, 9m, 77m, 1m, 3m);

        Assert.That(meal.CalculateNutrition().Fiber, Is.Zero);
        Assert.That(meal.CalculateNutrition().Calories, Is.EqualTo(710m));
    }
}

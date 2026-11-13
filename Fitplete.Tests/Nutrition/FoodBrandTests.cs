using Fitplete.Domain.Nutrition;
using Fitplete.Domain.Nutrition.Meals;
using NUnit.Framework;

namespace Fitplete.Tests.Nutrition;

[TestFixture]
public sealed class FoodBrandTests
{
    [Test]
    public void Constructor_BrandIsOptional()
    {
        var food = new Food("Chocolate biscuits", 480m, 5m, 65m, 22m, 3m);

        Assert.That(food.Brand, Is.Null);
    }

    [Test]
    public void Constructor_WithBrand_TrimsValue()
    {
        var food = new Food("Chocolate biscuits", 480m, 5m, 65m, 22m, 3m, brand: "  Oreo  ");

        Assert.That(food.Brand, Is.EqualTo("Oreo"));
    }

    [Test]
    public void Constructor_WhitespaceBrand_StoresNull()
    {
        var food = new Food("Chocolate biscuits", 480m, 5m, 65m, 22m, 3m, brand: "  ");

        Assert.That(food.Brand, Is.Null);
    }

    [Test]
    public void Update_ExplicitNullBrand_ClearsBrand()
    {
        var food = new Food("Chocolate biscuits", 480m, 5m, 65m, 22m, 3m, brand: "Oreo");

        food.Update("Chocolate biscuits", 480m, 5m, 65m, 22m, 3m, null);

        Assert.That(food.Brand, Is.Null);
    }

    [Test]
    public void Update_LegacySignature_PreservesBrand()
    {
        var food = new Food("Chocolate biscuits", 480m, 5m, 65m, 22m, 3m, brand: "Oreo");

        food.Update("Chocolate biscuits", 490m, 5m, 65m, 22m, 3m);

        Assert.That(food.Brand, Is.EqualTo("Oreo"));
        Assert.That(food.CaloriesPer100g, Is.EqualTo(490m));
    }

    [Test]
    public void Constructor_BrandOver100Characters_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
        {
            new Food("Chocolate biscuits", 480m, 5m, 65m, 22m, 3m, brand: new string('A', 101));
        });
    }

    [Test]
    public void MaximumBrandLength_IsAcceptedAfterTrimming()
    {
        string brand = new('B', 100);
        var food = new Food("Biscuits", 480m, 5m, 65m, 22m, 3m, brand: $"  {brand}  ");
        Assert.That(food.Brand, Is.EqualTo(brand));
    }

    [Test]
    public void Update_InvalidBrand_PreservesAllExistingValues()
    {
        var food = new Food("Biscuits", 480m, 5m, 65m, 22m, 3m, brand: "Oreo");
        Assert.Throws<ArgumentException>(() => food.Update("New name", 500m, 6m, 66m, 23m, 4m, new string('B', 101)));
        Assert.That(food.Name, Is.EqualTo("Biscuits"));
        Assert.That(food.Brand, Is.EqualTo("Oreo"));
        Assert.That(food.CalculateNutrition(100m), Is.EqualTo(new NutritionValues(480m, 5m, 65m, 22m, 3m)));
    }

    [Test]
    public void SameNameDifferentBrands_HaveSeparateIdentityAndNutrition()
    {
        var first = new Food("Chokoladekiks", 480m, 5m, 65m, 22m, 3m, brand: "Oreo");
        var second = new Food("Chokoladekiks", 420m, 4m, 60m, 18m, 2m, brand: "Other");
        Assert.That(first.Id, Is.Not.EqualTo(second.Id));
        Assert.That(first.Name, Is.EqualTo(second.Name));
        Assert.That(first.CalculateNutrition(100m).Calories, Is.Not.EqualTo(second.CalculateNutrition(100m).Calories));
    }

    [Test]
    public void ExistingRecipeAndMeal_PreserveBrandNameAndAllNutrientsAfterCatalogEdit()
    {
        var food = new Food("Chokoladekiks", 480m, 5m, 65m, 22m, 3m, brand: "Oreo");
        var recipe = new Recipe("Snack", 1);
        recipe.AddIngredient(food, 100m);
        var meal = MealEntry.CreateForFood(Guid.NewGuid(), new DateOnly(2026, 11, 13), MealType.Snack, food, 100m);
        food.Update("New biscuits", 500m, 6m, 66m, 23m, 4m, "New brand");

        Assert.That(recipe.Ingredients.Single().FoodNameSnapshot, Is.EqualTo("Chokoladekiks · Oreo"));
        Assert.That(meal.NameSnapshot, Is.EqualTo("Chokoladekiks · Oreo"));
        Assert.That(recipe.CalculateTotalNutrition(), Is.EqualTo(new NutritionValues(480m, 5m, 65m, 22m, 3m)));
        Assert.That(meal.CalculateNutrition(), Is.EqualTo(recipe.CalculateTotalNutrition()));
    }

    [Test]
    public void AddBrand_DoesNotRewriteExistingUnbrandedSnapshots()
    {
        var food = new Food("Biscuits", 480m, 5m, 65m, 22m, 3m);
        var recipe = new Recipe("Snack", 1);
        recipe.AddIngredient(food, 100m);
        food.Update("Biscuits", 490m, 5m, 65m, 22m, 3m, "Oreo");

        Assert.That(recipe.Ingredients.Single().FoodNameSnapshot, Is.EqualTo("Biscuits"));
        Assert.That(recipe.CalculateTotalNutrition().Calories, Is.EqualTo(480m));
        var newMeal = MealEntry.CreateForFood(Guid.NewGuid(), new DateOnly(2026, 11, 13), MealType.Snack, food, 100m);
        Assert.That(newMeal.NameSnapshot, Is.EqualTo("Biscuits · Oreo"));
        Assert.That(newMeal.CalculateNutrition().Calories, Is.EqualTo(490m));
    }

    [Test]
    public void MaximumNameAndBrand_FitRecipeAndMealSnapshotsWithoutTruncation()
    {
        var food = new Food(new string('N', 150), 480m, 5m, 65m, 22m, 3m, brand: new string('B', 100));
        var recipe = new Recipe("Snack", 1);
        recipe.AddIngredient(food, 100m);
        var meal = MealEntry.CreateForFood(Guid.NewGuid(), new DateOnly(2026, 11, 13), MealType.Snack, food, 100m);

        Assert.That(food.GetDisplayName(), Has.Length.EqualTo(253));
        Assert.That(recipe.Ingredients.Single().FoodNameSnapshot, Is.EqualTo(food.GetDisplayName()));
        Assert.That(meal.NameSnapshot, Is.EqualTo(food.GetDisplayName()));
    }
}

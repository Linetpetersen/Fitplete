using Fitplete.Domain.Nutrition;
using Fitplete.Domain.Nutrition.Meals;
using NUnit.Framework;

namespace Fitplete.Tests.Nutrition;

[TestFixture]
public sealed class MealEntryTests
{
    private static Food CreateOats()
    {
        return new Food(
            "Oats",
            370m,
            13m,
            60m,
            7m,
            10m);
    }

    [Test]
    public void CreateForFood_ValidData_CreatesEntry()
    {
        Guid userId = Guid.NewGuid();
        Food food = CreateOats();

        MealEntry entry = MealEntry.CreateForFood(
            userId,
            new DateOnly(2026, 11, 12),
            MealType.Breakfast,
            food,
            100m);

        Assert.That(entry.UserId, Is.EqualTo(userId));
        Assert.That(entry.Id, Is.Not.EqualTo(Guid.Empty));
        Assert.That(entry.Date, Is.EqualTo(new DateOnly(2026, 11, 12)));
        Assert.That(entry.MealType, Is.EqualTo(MealType.Breakfast));
        Assert.That(entry.ItemType, Is.EqualTo(MealItemType.Food));
        Assert.That(entry.SourceId, Is.EqualTo(food.Id));
        Assert.That(entry.NameSnapshot, Is.EqualTo("Oats"));
        Assert.That(entry.Amount, Is.EqualTo(100m));
        Assert.That(entry.CreatedAtUtc, Is.Not.EqualTo(default(DateTime)));
        Assert.That(entry.CreatedAtUtc.Kind, Is.EqualTo(DateTimeKind.Utc));
        Assert.That(entry.IsConsumed, Is.False);
    }

    [Test]
    public void CalculateNutrition_150Grams_ScalesCorrectly()
    {
        Food food = CreateOats();

        MealEntry entry = MealEntry.CreateForFood(
            Guid.NewGuid(),
            new DateOnly(2026, 11, 12),
            MealType.Breakfast,
            food,
            150m);

        NutritionValues result = entry.CalculateNutrition();

        Assert.That(result.Calories, Is.EqualTo(555m));
        Assert.That(result.Protein, Is.EqualTo(19.5m));
        Assert.That(result.Fiber, Is.EqualTo(15m));
        Assert.That(result, Is.EqualTo(new NutritionValues(555m, 19.5m, 90m, 10.5m, 15m)));
    }

    [Test]
    public void CalculateNutrition_RecipePortions_ScalesCorrectly()
    {
        NutritionValues perPortion = new(
            400m,
            25m,
            50m,
            10m,
            5m);

        MealEntry entry = MealEntry.CreateForRecipe(
            Guid.NewGuid(),
            new DateOnly(2026, 11, 12),
            MealType.Dinner,
            Guid.NewGuid(),
            "Wok",
            perPortion,
            1.5m);

        NutritionValues result = entry.CalculateNutrition();

        Assert.That(result.Calories, Is.EqualTo(600m));
        Assert.That(result.Protein, Is.EqualTo(37.5m));
        Assert.That(result.Carbohydrates, Is.EqualTo(75m));
        Assert.That(result, Is.EqualTo(new NutritionValues(600m, 37.5m, 75m, 15m, 7.5m)));
        Assert.That(entry.ItemType, Is.EqualTo(MealItemType.Recipe));
    }

    [Test]
    public void ExistingEntry_FoodChanges_KeepsSnapshot()
    {
        Food food = CreateOats();

        MealEntry entry = MealEntry.CreateForFood(
            Guid.NewGuid(),
            new DateOnly(2026, 11, 12),
            MealType.Breakfast,
            food,
            100m);

        food.Update(
            "Updated Oats",
            400m,
            15m,
            65m,
            8m,
            11m);

        NutritionValues result = entry.CalculateNutrition();

        Assert.That(result.Calories, Is.EqualTo(370m));
        Assert.That(result.Protein, Is.EqualTo(13m));
        Assert.That(entry.NameSnapshot, Is.EqualTo("Oats"));
        Assert.That(result, Is.EqualTo(new NutritionValues(370m, 13m, 60m, 7m, 10m)));

        entry.ChangeAmount(150m);
        Assert.That(entry.CalculateNutrition(), Is.EqualTo(new NutritionValues(555m, 19.5m, 90m, 10.5m, 15m)));
    }

    [Test]
    public void ChangeAmount_ValidAmount_RecalculatesNutrition()
    {
        Food food = CreateOats();

        MealEntry entry = MealEntry.CreateForFood(
            Guid.NewGuid(),
            new DateOnly(2026, 11, 12),
            MealType.Breakfast,
            food,
            100m);

        entry.ChangeAmount(200m);

        NutritionValues result = entry.CalculateNutrition();

        Assert.That(result.Calories, Is.EqualTo(740m));
    }

    [Test]
    public void MoveTo_ValidDate_ChangesMeal()
    {
        MealEntry entry = MealEntry.CreateForFood(
            Guid.NewGuid(),
            new DateOnly(2026, 11, 12),
            MealType.Breakfast,
            CreateOats(),
            100m);

        entry.MoveTo(
            new DateOnly(2026, 11, 13),
            MealType.Snack);

        Assert.That(entry.Date, Is.EqualTo(
            new DateOnly(2026, 11, 13)));

        Assert.That(entry.MealType, Is.EqualTo(MealType.Snack));
    }

    [Test]
    public void SetConsumed_True_MarksEntryConsumed()
    {
        MealEntry entry = MealEntry.CreateForFood(
            Guid.NewGuid(),
            new DateOnly(2026, 11, 12),
            MealType.Breakfast,
            CreateOats(),
            100m);

        entry.SetConsumed(true);

        Assert.That(entry.IsConsumed, Is.True);
        entry.SetConsumed(false);
        Assert.That(entry.IsConsumed, Is.False);
        Assert.That(entry.CalculateNutrition(), Is.EqualTo(new NutritionValues(370m, 13m, 60m, 7m, 10m)));
    }

    [Test]
    public void ChangeAmount_Zero_Throws()
    {
        MealEntry entry = MealEntry.CreateForFood(
            Guid.NewGuid(),
            new DateOnly(2026, 11, 12),
            MealType.Breakfast,
            CreateOats(),
            100m);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            entry.ChangeAmount(0m);
        });
    }

    [Test]
    public void CreateForFood_InvalidUserId_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
        {
            MealEntry.CreateForFood(
                Guid.Empty,
                new DateOnly(2026, 11, 12),
                MealType.Breakfast,
                CreateOats(),
                100m);
        });
    }

    [Test]
    public void ExistingEntry_RecipeChanges_KeepsNameAndPerPortionSnapshot()
    {
        var recipe = new Recipe("Oatmeal", 2);
        Food oats = CreateOats();
        recipe.AddIngredient(oats, 100m);
        MealEntry entry = MealEntry.CreateForRecipe(
            Guid.NewGuid(), new DateOnly(2026, 11, 12), MealType.Lunch,
            recipe.Id, recipe.Name, recipe.CalculatePerPortionNutrition(), 1.5m);

        recipe.ChangeIngredientAmount(oats.Id, 200m);
        recipe.UpdateDetails("Revised oatmeal", 1);

        Assert.That(entry.SourceId, Is.EqualTo(recipe.Id));
        Assert.That(entry.NameSnapshot, Is.EqualTo("Oatmeal"));
        Assert.That(entry.CalculateNutrition(), Is.EqualTo(new NutritionValues(277.5m, 9.75m, 45m, 5.25m, 7.5m)));

        entry.ChangeAmount(2m);
        Assert.That(entry.CalculateNutrition(), Is.EqualTo(new NutritionValues(370m, 13m, 60m, 7m, 10m)));
    }

    [TestCase(MealItemType.Food, "-1")]
    [TestCase(MealItemType.Food, "0")]
    [TestCase(MealItemType.Food, "100000.001")]
    [TestCase(MealItemType.Recipe, "-1")]
    [TestCase(MealItemType.Recipe, "0")]
    [TestCase(MealItemType.Recipe, "1000.001")]
    public void ChangeAmount_InvalidAmount_PreservesPreviousAmount(MealItemType itemType, string value)
    {
        MealEntry entry = CreateEntry(itemType, 1m);
        decimal amount = decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
        NutritionValues before = entry.CalculateNutrition();

        Assert.Throws<ArgumentOutOfRangeException>(() => entry.ChangeAmount(amount));
        Assert.That(entry.Amount, Is.EqualTo(1m));
        Assert.That(entry.CalculateNutrition(), Is.EqualTo(before));
    }

    [TestCase(MealItemType.Food, "0.001")]
    [TestCase(MealItemType.Food, "100000")]
    [TestCase(MealItemType.Recipe, "0.001")]
    [TestCase(MealItemType.Recipe, "1000")]
    public void Create_ValidAmountBoundaries_AreAccepted(MealItemType itemType, string value)
    {
        decimal amount = decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
        MealEntry entry = CreateEntry(itemType, amount);

        Assert.That(entry.Amount, Is.EqualTo(amount));
    }

    [TestCase(MealItemType.Food)]
    [TestCase(MealItemType.Recipe)]
    public void Create_ZeroAmount_IsRejected(MealItemType itemType)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CreateEntry(itemType, 0m));
    }

    [Test]
    public void CreateForFood_NullFood_IsRejected()
    {
        Assert.Throws<ArgumentNullException>(() => MealEntry.CreateForFood(
            Guid.NewGuid(), new DateOnly(2026, 11, 12), MealType.Breakfast, null!, 100m));
    }

    [Test]
    public void CreateForFood_DefaultDate_IsRejected()
    {
        Assert.Throws<ArgumentException>(() => MealEntry.CreateForFood(
            Guid.NewGuid(), default, MealType.Breakfast, CreateOats(), 100m));
    }

    [TestCase(-1)]
    [TestCase(0)]
    [TestCase(5)]
    public void CreateForFood_UndefinedMealType_IsRejected(int mealType)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MealEntry.CreateForFood(
            Guid.NewGuid(), new DateOnly(2026, 11, 12), (MealType)mealType, CreateOats(), 100m));
    }

    [Test]
    public void MoveTo_DefaultDate_LeavesOriginalDateAndCategory()
    {
        MealEntry entry = CreateEntry(MealItemType.Food, 100m);

        Assert.Throws<ArgumentException>(() => entry.MoveTo(default, MealType.Dinner));
        Assert.That(entry.Date, Is.EqualTo(new DateOnly(2026, 11, 12)));
        Assert.That(entry.MealType, Is.EqualTo(MealType.Breakfast));
    }

    [Test]
    public void MoveTo_UndefinedMealType_LeavesOriginalDateAndCategory()
    {
        MealEntry entry = CreateEntry(MealItemType.Food, 100m);

        Assert.Throws<ArgumentOutOfRangeException>(() => entry.MoveTo(new DateOnly(2026, 11, 13), (MealType)0));
        Assert.That(entry.Date, Is.EqualTo(new DateOnly(2026, 11, 12)));
        Assert.That(entry.MealType, Is.EqualTo(MealType.Breakfast));
    }

    [Test]
    public void MoveTo_PreservesOwnerSnapshotNutritionAndConsumedStatus()
    {
        MealEntry entry = CreateEntry(MealItemType.Recipe, 1.5m);
        Guid id = entry.Id;
        Guid owner = entry.UserId;
        Guid sourceId = entry.SourceId;
        DateTime created = entry.CreatedAtUtc;
        NutritionValues before = entry.CalculateNutrition();
        entry.SetConsumed(true);

        entry.MoveTo(new DateOnly(2026, 11, 13), MealType.Snack);

        Assert.That(entry.Id, Is.EqualTo(id));
        Assert.That(entry.UserId, Is.EqualTo(owner));
        Assert.That(entry.SourceId, Is.EqualTo(sourceId));
        Assert.That(entry.CreatedAtUtc, Is.EqualTo(created));
        Assert.That(entry.IsConsumed, Is.True);
        Assert.That(entry.NameSnapshot, Is.EqualTo("Wok"));
        Assert.That(entry.CalculateNutrition(), Is.EqualTo(before));
    }

    [Test]
    public void CreateForRecipe_EmptySourceId_IsRejected()
    {
        Assert.Throws<ArgumentException>(() => MealEntry.CreateForRecipe(
            Guid.NewGuid(), new DateOnly(2026, 11, 12), MealType.Lunch,
            Guid.Empty, "Wok", new NutritionValues(400m, 25m, 50m, 10m, 5m), 1m));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    public void CreateForRecipe_BlankName_IsRejected(string? name)
    {
        Assert.Throws<ArgumentException>(() => MealEntry.CreateForRecipe(
            Guid.NewGuid(), new DateOnly(2026, 11, 12), MealType.Lunch,
            Guid.NewGuid(), name!, new NutritionValues(400m, 25m, 50m, 10m, 5m), 1m));
    }

    [Test]
    public void CreateForRecipe_NameLengthIsValidatedAfterTrimming()
    {
        Guid owner = Guid.NewGuid();
        Guid recipe = Guid.NewGuid();
        var nutrition = new NutritionValues(400m, 25m, 50m, 10m, 5m);
        DateOnly date = new(2026, 11, 12);
        string maximumName = new('a', 150);

        MealEntry entry = MealEntry.CreateForRecipe(owner, date, MealType.Lunch,
            recipe, $"  {maximumName}  ", nutrition, 1m);

        Assert.That(entry.NameSnapshot, Is.EqualTo(maximumName));
        Assert.Throws<ArgumentException>(() => MealEntry.CreateForRecipe(owner, date, MealType.Lunch,
            recipe, new string('a', 151), nutrition, 1m));
    }

    [Test]
    public void CreateForRecipe_NullNutrition_IsRejected()
    {
        Assert.Throws<ArgumentNullException>(() => MealEntry.CreateForRecipe(
            Guid.NewGuid(), new DateOnly(2026, 11, 12), MealType.Lunch,
            Guid.NewGuid(), "Wok", null!, 1m));
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public void CreateForRecipe_AnyNegativeNutrient_IsRejected(int index)
    {
        decimal[] values = [400m, 25m, 50m, 10m, 5m];
        values[index] = -0.001m;
        var nutrition = new NutritionValues(values[0], values[1], values[2], values[3], values[4]);

        Assert.Throws<ArgumentOutOfRangeException>(() => MealEntry.CreateForRecipe(
            Guid.NewGuid(), new DateOnly(2026, 11, 12), MealType.Lunch,
            Guid.NewGuid(), "Wok", nutrition, 1m));
    }

    private static MealEntry CreateEntry(MealItemType itemType, decimal amount)
    {
        Guid user = Guid.NewGuid();
        DateOnly date = new(2026, 11, 12);
        return itemType == MealItemType.Food
            ? MealEntry.CreateForFood(user, date, MealType.Breakfast, CreateOats(), amount)
            : MealEntry.CreateForRecipe(user, date, MealType.Dinner, Guid.NewGuid(),
                "Wok", new NutritionValues(400m, 25m, 50m, 10m, 5m), amount);
    }
}

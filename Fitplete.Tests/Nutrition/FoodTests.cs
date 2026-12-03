using Fitplete.Domain.Nutrition;
using NUnit.Framework;

namespace Fitplete.Tests.Nutrition;

[TestFixture]
public sealed class FoodTests
{
    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public void Nutrients_OutsideSqlPrecision_AreRejectedWithoutChangingFood(int field)
    {
        Food food = CreateOats();
        foreach (decimal invalid in new[] { -0.001m, 1000000m, 0.0001m, 12.3456m, decimal.MaxValue })
        {
            decimal[] values = [370m, 13m, 60m, 7m, 10m];
            values[field] = invalid;
            Assert.Catch<ArgumentException>(() => new Food("New", values[0], values[1], values[2], values[3], values[4]));
            Assert.Catch<ArgumentException>(() => food.Update("Changed", values[0], values[1], values[2], values[3], values[4], "Changed brand"));
            Assert.That(food.Name, Is.EqualTo("Oats"));
            Assert.That(food.Brand, Is.Null);
            Assert.That(food.CalculateNutrition(100m), Is.EqualTo(new NutritionValues(370m, 13m, 60m, 7m, 10m)));
        }
    }

    [Test]
    public void Nutrients_SqlBoundariesAndUnknownFiber_AreAcceptedExactly()
    {
        var food = new Food("Boundary", 999999.999m, 0m, 123.456m, 1.2300m, null);
        Assert.That(food.CaloriesPer100g, Is.EqualTo(999999.999m));
        Assert.That(food.ProteinPer100g, Is.Zero);
        Assert.That(food.CarbohydratesPer100g, Is.EqualTo(123.456m));
        Assert.That(food.FatPer100g, Is.EqualTo(1.23m));
        Assert.That(food.FiberPer100g, Is.Null);
        food.Update("Boundary", 0m, 999999.999m, 999999.999m, 999999.999m, 999999.999m);
        Assert.That(food.FiberPer100g, Is.EqualTo(999999.999m));
    }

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
    public void Constructor_ValidData_CreatesFood()
    {
        Food food = CreateOats();

        Assert.That(food.Id, Is.Not.EqualTo(Guid.Empty));
        Assert.That(food.Name, Is.EqualTo("Oats"));
        Assert.That(food.CaloriesPer100g, Is.EqualTo(370m));
    }

    [Test]
    public void CalculateNutrition_100Grams_ReturnsOriginalValues()
    {
        Food food = CreateOats();

        NutritionValues result = food.CalculateNutrition(100m);

        Assert.That(result.Calories, Is.EqualTo(370m));
        Assert.That(result.Protein, Is.EqualTo(13m));
        Assert.That(result.Carbohydrates, Is.EqualTo(60m));
        Assert.That(result.Fat, Is.EqualTo(7m));
        Assert.That(result.Fiber, Is.EqualTo(10m));
    }

    [Test]
    public void CalculateNutrition_150Grams_ScalesCorrectly()
    {
        Food food = CreateOats();

        NutritionValues result = food.CalculateNutrition(150m);

        Assert.That(result.Calories, Is.EqualTo(555m));
        Assert.That(result.Protein, Is.EqualTo(19.5m));
        Assert.That(result.Carbohydrates, Is.EqualTo(90m));
        Assert.That(result.Fat, Is.EqualTo(10.5m));
        Assert.That(result.Fiber, Is.EqualTo(15m));
    }

    [Test]
    public void CalculateNutrition_ZeroGrams_ReturnsZero()
    {
        Food food = CreateOats();

        NutritionValues result = food.CalculateNutrition(0m);

        Assert.That(result.Calories, Is.Zero);
        Assert.That(result.Protein, Is.Zero);
        Assert.That(result.Carbohydrates, Is.Zero);
        Assert.That(result.Fat, Is.Zero);
        Assert.That(result.Fiber, Is.Zero);
    }

    [Test]
    public void CalculateNutrition_NegativeGrams_Throws()
    {
        Food food = CreateOats();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            food.CalculateNutrition(-10m);
        });
    }

    [Test]
    public void Update_ValidValues_ChangesFood()
    {
        Food food = CreateOats();

        food.Update(
            "Wholegrain Oats",
            380m,
            14m,
            61m,
            8m,
            11m);

        Assert.That(food.Name, Is.EqualTo("Wholegrain Oats"));
        Assert.That(food.CaloriesPer100g, Is.EqualTo(380m));
        Assert.That(food.ProteinPer100g, Is.EqualTo(14m));
    }

    [Test]
    public void Constructor_NegativeNutrition_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            Food food = new Food(
                "Invalid Food",
                100m,
                -5m,
                10m,
                2m,
                1m);
        });
    }

    [Test]
    public void Constructor_EmptyName_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
        {
            Food food = new Food(
                "",
                100m,
                10m,
                10m,
                2m,
                1m);
        });
    }
}

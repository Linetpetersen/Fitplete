using Fitplete.Domain.Nutrition;
using NUnit.Framework;

namespace Fitplete.Tests.Nutrition;

[TestFixture]
public sealed class RecipeTests
{
    private static Food CreateOats() => new("Oats", 370m, 13m, 60m, 7m, 10m);
    private static Food CreateMilk() => new("Milk", 35m, 3.5m, 5m, 0.1m, 0m);

    [Test]
    public void Constructor_ValidData_CreatesRecipe()
    {
        Guid userId = Guid.NewGuid();
        var recipe = new Recipe("  Oatmeal  ", 2, userId);

        Assert.Multiple(() =>
        {
            Assert.That(recipe.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(recipe.Name, Is.EqualTo("Oatmeal"));
            Assert.That(recipe.Portions, Is.EqualTo(2));
            Assert.That(recipe.CreatedByUserId, Is.EqualTo(userId));
            Assert.That(recipe.Ingredients, Is.Empty);
        });
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void Constructor_BlankName_Throws(string? name)
    {
        Assert.Throws<ArgumentException>(() => new Recipe(name!, 2));
    }

    [Test]
    public void Constructor_NameTooLong_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Recipe(new string('a', 151), 2));
    }

    [Test]
    public void Constructor_MaximumTrimmedNameLength_IsAccepted()
    {
        string name = new('a', 150);
        var recipe = new Recipe($"  {name}  ", 2);

        Assert.That(recipe.Name, Is.EqualTo(name));
    }

    [TestCase(-1)]
    [TestCase(0)]
    [TestCase(1001)]
    public void Constructor_InvalidPortions_Throws(int portions)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Recipe("Oatmeal", portions));
    }

    [TestCase(1)]
    [TestCase(1000)]
    public void Constructor_PortionBoundaries_AreAccepted(int portions)
    {
        var recipe = new Recipe("Oatmeal", portions);

        Assert.That(recipe.Portions, Is.EqualTo(portions));
        Assert.That(recipe.CreatedByUserId, Is.Null);
    }

    [Test]
    public void Constructor_EmptyCreatorId_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Recipe("Oatmeal", 2, Guid.Empty));
    }

    [Test]
    public void AddIngredient_ValidFood_CapturesIdentityAmountAndNutrition()
    {
        var recipe = new Recipe("Oatmeal", 2);
        Food oats = CreateOats();

        recipe.AddIngredient(oats, 100m);

        RecipeIngredient ingredient = recipe.Ingredients.Single();
        Assert.Multiple(() =>
        {
            Assert.That(ingredient.RecipeId, Is.EqualTo(recipe.Id));
            Assert.That(ingredient.FoodId, Is.EqualTo(oats.Id));
            Assert.That(ingredient.Grams, Is.EqualTo(100m));
            Assert.That(ingredient.CaloriesPer100g, Is.EqualTo(370m));
            Assert.That(ingredient.ProteinPer100g, Is.EqualTo(13m));
            Assert.That(ingredient.CarbohydratesPer100g, Is.EqualTo(60m));
            Assert.That(ingredient.FatPer100g, Is.EqualTo(7m));
            Assert.That(ingredient.FiberPer100g, Is.EqualTo(10m));
        });
    }

    [Test]
    public void AddIngredient_DuplicateFood_ThrowsWithoutChangingOriginal()
    {
        var recipe = new Recipe("Oatmeal", 2);
        Food oats = CreateOats();
        recipe.AddIngredient(oats, 100m);

        Assert.Throws<InvalidOperationException>(() => recipe.AddIngredient(oats, 50m));

        Assert.That(recipe.Ingredients, Has.Count.EqualTo(1));
        Assert.That(recipe.Ingredients.Single().Grams, Is.EqualTo(100m));
    }

    [Test]
    public void AddIngredient_NullFood_ThrowsWithoutAddingIngredient()
    {
        var recipe = new Recipe("Oatmeal", 2);

        Assert.Throws<ArgumentNullException>(() => recipe.AddIngredient(null!, 100m));
        Assert.That(recipe.Ingredients, Is.Empty);
    }

    [TestCase("-1")]
    [TestCase("0")]
    [TestCase("100000.001")]
    public void AddIngredient_InvalidGrams_ThrowsWithoutAddingIngredient(string value)
    {
        var recipe = new Recipe("Oatmeal", 2);
        decimal grams = decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Throws<ArgumentOutOfRangeException>(() => recipe.AddIngredient(CreateOats(), grams));
        Assert.That(recipe.Ingredients, Is.Empty);
    }

    [TestCase("0.001")]
    [TestCase("100000")]
    public void AddIngredient_ValidGramBoundaries_AreAccepted(string value)
    {
        var recipe = new Recipe("Oatmeal", 2);
        decimal grams = decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

        recipe.AddIngredient(CreateOats(), grams);

        Assert.That(recipe.Ingredients.Single().Grams, Is.EqualTo(grams));
    }

    [Test]
    public void IngredientConstructor_EmptyRecipeId_Throws()
    {
        Assert.Throws<ArgumentException>(() => new RecipeIngredient(Guid.Empty, CreateOats(), 100m));
    }

    [Test]
    public void IngredientConstructor_NullFood_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new RecipeIngredient(Guid.NewGuid(), null!, 100m));
    }

    [Test]
    public void ChangeIngredientAmount_UpdatesGramsAndNutrition()
    {
        var recipe = new Recipe("Oatmeal", 2);
        Food oats = CreateOats();
        recipe.AddIngredient(oats, 100m);

        recipe.ChangeIngredientAmount(oats.Id, 150m);

        Assert.That(recipe.Ingredients.Single().Grams, Is.EqualTo(150m));
        Assert.That(recipe.CalculateTotalNutrition(), Is.EqualTo(new NutritionValues(555m, 19.5m, 90m, 10.5m, 15m)));
    }

    [TestCase("-1")]
    [TestCase("0")]
    [TestCase("100000.001")]
    public void ChangeIngredientAmount_InvalidGrams_PreservesOriginalAmount(string value)
    {
        var recipe = new Recipe("Oatmeal", 2);
        Food oats = CreateOats();
        recipe.AddIngredient(oats, 100m);
        decimal grams = decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Throws<ArgumentOutOfRangeException>(() => recipe.ChangeIngredientAmount(oats.Id, grams));
        Assert.That(recipe.Ingredients.Single().Grams, Is.EqualTo(100m));
    }

    [Test]
    public void ChangeIngredientAmount_MissingFood_Throws()
    {
        var recipe = new Recipe("Oatmeal", 2);

        Assert.Throws<KeyNotFoundException>(() => recipe.ChangeIngredientAmount(Guid.NewGuid(), 100m));
    }

    [Test]
    public void RemoveIngredient_RemovesOnlySelectedFood()
    {
        var recipe = new Recipe("Oatmeal", 2);
        Food oats = CreateOats();
        Food milk = CreateMilk();
        recipe.AddIngredient(oats, 100m);
        recipe.AddIngredient(milk, 200m);

        recipe.RemoveIngredient(oats.Id);

        Assert.That(recipe.Ingredients.Single().FoodId, Is.EqualTo(milk.Id));
        Assert.That(recipe.CalculateTotalNutrition(), Is.EqualTo(new NutritionValues(70m, 7m, 10m, 0.2m, 0m)));
    }

    [Test]
    public void RemoveIngredient_MissingFood_Throws()
    {
        var recipe = new Recipe("Oatmeal", 2);

        Assert.Throws<KeyNotFoundException>(() => recipe.RemoveIngredient(Guid.NewGuid()));
    }

    [Test]
    public void CalculateNutrition_TwoIngredients_ReturnsCorrectTotalAndPerPortion()
    {
        var recipe = new Recipe("Oatmeal", 2);
        recipe.AddIngredient(CreateOats(), 100m);
        recipe.AddIngredient(CreateMilk(), 200m);

        Assert.Multiple(() =>
        {
            Assert.That(recipe.CalculateTotalNutrition(), Is.EqualTo(new NutritionValues(440m, 20m, 70m, 7.2m, 10m)));
            Assert.That(recipe.CalculatePerPortionNutrition(), Is.EqualTo(new NutritionValues(220m, 10m, 35m, 3.6m, 5m)));
        });
    }

    [Test]
    public void CalculateNutrition_EmptyRecipe_ReturnsZero()
    {
        var recipe = new Recipe("Oatmeal", 2);
        var zero = new NutritionValues(0m, 0m, 0m, 0m, 0m);

        Assert.That(recipe.CalculateTotalNutrition(), Is.EqualTo(zero));
        Assert.That(recipe.CalculatePerPortionNutrition(), Is.EqualTo(zero));
    }

    [Test]
    public void UpdateDetails_ValidData_UpdatesNamePortionsAndPerPortionNutrition()
    {
        var recipe = new Recipe("Oatmeal", 2);
        recipe.AddIngredient(CreateOats(), 100m);
        recipe.AddIngredient(CreateMilk(), 200m);

        recipe.UpdateDetails("  Protein Oatmeal  ", 4);

        Assert.That(recipe.Name, Is.EqualTo("Protein Oatmeal"));
        Assert.That(recipe.Portions, Is.EqualTo(4));
        Assert.That(recipe.CalculatePerPortionNutrition(), Is.EqualTo(new NutritionValues(110m, 5m, 17.5m, 1.8m, 2.5m)));
    }

    [Test]
    public void UpdateDetails_InvalidData_PreservesOriginalDetails()
    {
        var recipe = new Recipe("Oatmeal", 2);

        Assert.Throws<ArgumentOutOfRangeException>(() => recipe.UpdateDetails("New name", 0));
        Assert.Throws<ArgumentException>(() => recipe.UpdateDetails(" ", 4));

        Assert.That(recipe.Name, Is.EqualTo("Oatmeal"));
        Assert.That(recipe.Portions, Is.EqualTo(2));
    }

    [Test]
    public void CalculateNutrition_UpdatedCatalogFood_PreservesAllSnapshotValues()
    {
        var recipe = new Recipe("Oatmeal", 2);
        Food oats = CreateOats();
        recipe.AddIngredient(oats, 100m);
        NutritionValues before = recipe.CalculateTotalNutrition();

        oats.Update("Updated Oats", 400m, 15m, 65m, 8m, 11m);

        Assert.Multiple(() =>
        {
            Assert.That(recipe.Ingredients.Single().CalculateNutrition(), Is.EqualTo(before));
            Assert.That(recipe.CalculateTotalNutrition(), Is.EqualTo(before));
            Assert.That(recipe.CalculatePerPortionNutrition(), Is.EqualTo(new NutritionValues(185m, 6.5m, 30m, 3.5m, 5m)));
            Assert.That(oats.CalculateNutrition(100m), Is.EqualTo(new NutritionValues(400m, 15m, 65m, 8m, 11m)));
        });
    }

    [Test]
    public void ChangeAmountAndPortions_AfterCatalogEdit_UsesOriginalSnapshot()
    {
        var recipe = new Recipe("Oatmeal", 2);
        Food oats = CreateOats();
        recipe.AddIngredient(oats, 100m);
        oats.Update("Updated Oats", 400m, 15m, 65m, 8m, 11m);

        recipe.ChangeIngredientAmount(oats.Id, 150m);
        recipe.UpdateDetails("Oatmeal", 3);

        Assert.That(recipe.CalculateTotalNutrition(), Is.EqualTo(new NutritionValues(555m, 19.5m, 90m, 10.5m, 15m)));
        Assert.That(recipe.CalculatePerPortionNutrition(), Is.EqualTo(new NutritionValues(185m, 6.5m, 30m, 3.5m, 5m)));
    }

    [Test]
    public void AddIngredient_AfterCatalogEdit_NewRecipeCapturesCurrentValues()
    {
        Food oats = CreateOats();
        var originalRecipe = new Recipe("Original", 1);
        originalRecipe.AddIngredient(oats, 100m);
        oats.Update("Updated Oats", 400m, 15m, 65m, 8m, 11m);
        var newRecipe = new Recipe("New", 1);

        newRecipe.AddIngredient(oats, 100m);

        Assert.That(originalRecipe.CalculateTotalNutrition(), Is.EqualTo(new NutritionValues(370m, 13m, 60m, 7m, 10m)));
        Assert.That(newRecipe.CalculateTotalNutrition(), Is.EqualTo(new NutritionValues(400m, 15m, 65m, 8m, 11m)));
    }

    [Test]
    public void Ingredients_CannotBeModifiedThroughCollection()
    {
        var recipe = new Recipe("Oatmeal", 2);
        Food oats = CreateOats();
        recipe.AddIngredient(oats, 100m);

        var collection = (ICollection<RecipeIngredient>)recipe.Ingredients;
        Assert.Throws<NotSupportedException>(() => collection.Clear());
        Assert.That(recipe.Ingredients, Has.Count.EqualTo(1));
    }
}

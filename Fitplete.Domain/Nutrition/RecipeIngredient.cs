namespace Fitplete.Domain.Nutrition;

public sealed class RecipeIngredient
{
    public Guid RecipeId { get; private set; }
    public Guid FoodId { get; private set; }
    public string FoodNameSnapshot { get; private set; } = string.Empty;
    public decimal Grams { get; private set; }

    // These values belong to the recipe and never track later catalog edits.
    public decimal CaloriesPer100g { get; private set; }
    public decimal ProteinPer100g { get; private set; }
    public decimal CarbohydratesPer100g { get; private set; }
    public decimal FatPer100g { get; private set; }
    public decimal? FiberPer100g { get; private set; }

    private RecipeIngredient()
    {
    }

    public RecipeIngredient(Guid recipeId, Food food, decimal grams)
    {
        if (recipeId == Guid.Empty)
        {
            throw new ArgumentException("Invalid recipe ID.", nameof(recipeId));
        }

        ArgumentNullException.ThrowIfNull(food);

        if (food.Id == Guid.Empty)
        {
            throw new ArgumentException("Invalid food ID.", nameof(food));
        }

        RecipeId = recipeId;
        FoodId = food.Id;
        FoodNameSnapshot = food.GetDisplayName();
        CaloriesPer100g = food.CaloriesPer100g;
        ProteinPer100g = food.ProteinPer100g;
        CarbohydratesPer100g = food.CarbohydratesPer100g;
        FatPer100g = food.FatPer100g;
        FiberPer100g = food.FiberPer100g;

        ChangeGrams(grams);
    }

    public void ChangeGrams(decimal grams)
    {
        if (grams <= 0m || grams > 100000m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(grams),
                "Grams must be greater than 0 and at most 100000.");
        }

        Grams = grams;
    }

    public NutritionValues CalculateNutrition()
    {
        decimal factor = Grams / 100m;

        return new NutritionValues(
            CaloriesPer100g * factor,
            ProteinPer100g * factor,
            CarbohydratesPer100g * factor,
            FatPer100g * factor,
            (FiberPer100g ?? 0m) * factor);
    }
}

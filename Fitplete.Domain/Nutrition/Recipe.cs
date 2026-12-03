namespace Fitplete.Domain.Nutrition;

public sealed class Recipe
{
    private readonly List<RecipeIngredient> _ingredients = [];

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public int Portions { get; private set; }
    public int Revision { get; private set; } = 1;
    public Guid? CreatedByUserId { get; private set; }

    public IReadOnlyCollection<RecipeIngredient> Ingredients => _ingredients.AsReadOnly();

    private Recipe()
    {
    }

    public Recipe(string name, int portions, Guid? createdByUserId = null)
    {
        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException("Invalid creator ID.", nameof(createdByUserId));
        }

        Id = Guid.NewGuid();
        CreatedByUserId = createdByUserId;

        UpdateDetails(name, portions);
    }

    public void IncrementRevision()
    {
        Revision = checked(Revision + 1);
    }

    public void UpdateDetails(string name, int portions)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 150)
        {
            throw new ArgumentException(
                "Recipe name must contain 1 to 150 characters.",
                nameof(name));
        }

        if (portions < 1 || portions > 1000)
        {
            throw new ArgumentOutOfRangeException(nameof(portions));
        }

        Name = name.Trim();
        Portions = portions;
    }

    public void AddIngredient(Food food, decimal grams)
    {
        ArgumentNullException.ThrowIfNull(food);

        if (_ingredients.Any(ingredient => ingredient.FoodId == food.Id))
        {
            throw new InvalidOperationException("Food already exists in the recipe.");
        }

        _ingredients.Add(new RecipeIngredient(Id, food, grams));
    }

    public void ChangeIngredientAmount(Guid foodId, decimal grams)
    {
        FindIngredient(foodId).ChangeGrams(grams);
    }

    public void RemoveIngredient(Guid foodId)
    {
        _ingredients.Remove(FindIngredient(foodId));
    }

    public NutritionValues CalculateTotalNutrition()
    {
        decimal calories = 0m;
        decimal protein = 0m;
        decimal carbohydrates = 0m;
        decimal fat = 0m;
        decimal fiber = 0m;

        foreach (RecipeIngredient ingredient in _ingredients)
        {
            NutritionValues values = ingredient.CalculateNutrition();

            calories += values.Calories;
            protein += values.Protein;
            carbohydrates += values.Carbohydrates;
            fat += values.Fat;
            fiber += values.Fiber;
        }

        return new NutritionValues(calories, protein, carbohydrates, fat, fiber);
    }

    public NutritionValues CalculatePerPortionNutrition()
    {
        NutritionValues total = CalculateTotalNutrition();

        return new NutritionValues(
            total.Calories / Portions,
            total.Protein / Portions,
            total.Carbohydrates / Portions,
            total.Fat / Portions,
            total.Fiber / Portions);
    }

    private RecipeIngredient FindIngredient(Guid foodId)
    {
        return _ingredients.FirstOrDefault(ingredient => ingredient.FoodId == foodId)
            ?? throw new KeyNotFoundException("Ingredient was not found.");
    }
}

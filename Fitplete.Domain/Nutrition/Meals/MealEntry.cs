using Fitplete.Domain.Nutrition;

namespace Fitplete.Domain.Nutrition.Meals;

public sealed class MealEntry
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public DateOnly Date { get; private set; }
    public MealType MealType { get; private set; }
    public MealItemType ItemType { get; private set; }
    public Guid SourceId { get; private set; }
    public string NameSnapshot { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public bool IsConsumed { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public decimal CaloriesPerUnit { get; private set; }
    public decimal ProteinPerUnit { get; private set; }
    public decimal CarbohydratesPerUnit { get; private set; }
    public decimal FatPerUnit { get; private set; }
    public decimal FiberPerUnit { get; private set; }

    private MealEntry()
    {
    }

    private MealEntry(
        Guid userId,
        DateOnly date,
        MealType mealType,
        MealItemType itemType,
        Guid sourceId,
        string name,
        decimal amount,
        NutritionValues nutritionPerUnit)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                "A valid user ID is required.",
                nameof(userId));
        }

        if (date == default)
        {
            throw new ArgumentException(
                "A valid date is required.",
                nameof(date));
        }

        if (!Enum.IsDefined(mealType))
        {
            throw new ArgumentOutOfRangeException(nameof(mealType));
        }

        if (!Enum.IsDefined(itemType))
        {
            throw new ArgumentOutOfRangeException(nameof(itemType));
        }

        if (sourceId == Guid.Empty)
        {
            throw new ArgumentException(
                "A valid source ID is required.",
                nameof(sourceId));
        }

        if (string.IsNullOrWhiteSpace(name) ||
            name.Trim().Length > (itemType == MealItemType.Food ? Food.MaxDisplayNameLength : 150))
        {
            throw new ArgumentException(
                "Name is empty or exceeds the allowed snapshot length.",
                nameof(name));
        }

        ArgumentNullException.ThrowIfNull(nutritionPerUnit);

        if (nutritionPerUnit.Calories < 0 ||
            nutritionPerUnit.Protein < 0 ||
            nutritionPerUnit.Carbohydrates < 0 ||
            nutritionPerUnit.Fat < 0 ||
            nutritionPerUnit.Fiber < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(nutritionPerUnit));
        }

        Id = Guid.NewGuid();
        UserId = userId;
        Date = date;
        MealType = mealType;
        ItemType = itemType;
        SourceId = sourceId;
        NameSnapshot = name.Trim();
        CreatedAtUtc = DateTime.UtcNow;

        CaloriesPerUnit = nutritionPerUnit.Calories;
        ProteinPerUnit = nutritionPerUnit.Protein;
        CarbohydratesPerUnit = nutritionPerUnit.Carbohydrates;
        FatPerUnit = nutritionPerUnit.Fat;
        FiberPerUnit = nutritionPerUnit.Fiber;

        ChangeAmount(amount);
    }

    public static MealEntry CreateForFood(
        Guid userId,
        DateOnly date,
        MealType mealType,
        Food food,
        decimal grams)
    {
        ArgumentNullException.ThrowIfNull(food);

        NutritionValues nutrition = food.CalculateNutrition(100m);

        return new MealEntry(
            userId,
            date,
            mealType,
            MealItemType.Food,
            food.Id,
            food.GetDisplayName(),
            grams,
            nutrition);
    }

    public static MealEntry CreateForRecipe(
        Guid userId,
        DateOnly date,
        MealType mealType,
        Guid recipeId,
        string recipeName,
        NutritionValues nutritionPerPortion,
        decimal portions)
    {
        return new MealEntry(
            userId,
            date,
            mealType,
            MealItemType.Recipe,
            recipeId,
            recipeName,
            portions,
            nutritionPerPortion);
    }

    public void ChangeAmount(decimal amount)
    {
        decimal maximum = ItemType == MealItemType.Food
            ? 100000m
            : 1000m;

        if (amount <= 0 || amount > maximum)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount));
        }

        Amount = amount;
    }

    public void MoveTo(DateOnly date, MealType mealType)
    {
        if (date == default)
        {
            throw new ArgumentException(
                "A valid date is required.",
                nameof(date));
        }

        if (!Enum.IsDefined(mealType))
        {
            throw new ArgumentOutOfRangeException(nameof(mealType));
        }

        Date = date;
        MealType = mealType;
    }

    public void SetConsumed(bool isConsumed)
    {
        IsConsumed = isConsumed;
    }

    public NutritionValues CalculateNutrition()
    {
        decimal factor = ItemType == MealItemType.Food
            ? Amount / 100m
            : Amount;

        return new NutritionValues(
            CaloriesPerUnit * factor,
            ProteinPerUnit * factor,
            CarbohydratesPerUnit * factor,
            FatPerUnit * factor,
            FiberPerUnit * factor);
    }
}

namespace Fitplete.Domain.Nutrition;

public sealed class NutritionGoal
{
    public Guid UserId { get; private set; }
    public decimal Calories { get; private set; }
    public decimal Protein { get; private set; }
    public decimal Carbohydrates { get; private set; }
    public decimal Fat { get; private set; }
    public decimal Fiber { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    private NutritionGoal()
    {
    }

    public NutritionGoal(
        Guid userId,
        decimal calories,
        decimal protein,
        decimal carbohydrates,
        decimal fat,
        decimal fiber)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("Invalid user ID.", nameof(userId));
        }

        UserId = userId;
        Update(calories, protein, carbohydrates, fat, fiber);
    }

    public void Update(
        decimal calories,
        decimal protein,
        decimal carbohydrates,
        decimal fat,
        decimal fiber)
    {
        Validate(calories, 10000m, nameof(calories));
        Validate(protein, 1000m, nameof(protein));
        Validate(carbohydrates, 1000m, nameof(carbohydrates));
        Validate(fat, 1000m, nameof(fat));
        Validate(fiber, 200m, nameof(fiber));

        Calories = calories;
        Protein = protein;
        Carbohydrates = carbohydrates;
        Fat = fat;
        Fiber = fiber;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    private static void Validate(decimal value, decimal maximum, string name)
    {
        if (value < 0 || value > maximum)
        {
            throw new ArgumentOutOfRangeException(name);
        }
    }
}

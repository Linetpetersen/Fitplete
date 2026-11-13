using System.ComponentModel.DataAnnotations;

namespace Fitplete.Mobile.Models;

public enum MobileMealType
{
    Breakfast = 1,
    Lunch = 2,
    Dinner = 3,
    Snack = 4
}

public enum MobileMealItemType
{
    Food = 1,
    Recipe = 2
}

public sealed class MealForm
{
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    public MobileMealType MealType { get; set; } = MobileMealType.Breakfast;

    public MobileMealItemType ItemType { get; set; } = MobileMealItemType.Food;

    public Guid SourceId { get; set; }

    [System.ComponentModel.DataAnnotations.RangeAttribute(typeof(decimal), "0.001", "100000", ParseLimitsInInvariantCulture = true, ErrorMessage = "Angiv en positiv mængde.")]
    public decimal Amount { get; set; } = 100m;

    public bool IsConsumed { get; set; }
}

public sealed record CreateMobileMealRequest(
    DateOnly Date,
    MobileMealType MealType,
    MobileMealItemType ItemType,
    Guid SourceId,
    decimal Amount,
    bool IsConsumed);

public sealed record UpdateMobileMealRequest(
    DateOnly Date,
    MobileMealType MealType,
    decimal Amount,
    bool IsConsumed);

public sealed class MealNutritionValues
{
    public decimal Calories { get; set; }
    public decimal Protein { get; set; }
    public decimal Carbohydrates { get; set; }
    public decimal Fat { get; set; }
    public decimal Fiber { get; set; }
}

public sealed class MealEntryItem
{
    public Guid Id { get; set; }
    public DateOnly Date { get; set; }
    public MobileMealType MealType { get; set; }
    public MobileMealItemType ItemType { get; set; }
    public Guid SourceId { get; set; }
    public string NameSnapshot { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public bool IsConsumed { get; set; }
    public MealNutritionValues Nutrition { get; set; } = new();
}

public sealed class MealDayItem
{
    public DateOnly Date { get; set; }
    public List<MealEntryItem> Entries { get; set; } = [];
    public MealNutritionValues TotalNutrition { get; set; } = new();
    public MealNutritionValues PlannedNutrition { get; set; } = new();
    public MealNutritionValues ConsumedNutrition { get; set; } = new();
}

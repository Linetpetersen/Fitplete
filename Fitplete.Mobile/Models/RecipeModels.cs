using System.ComponentModel.DataAnnotations;

namespace Fitplete.Mobile.Models;

public sealed class RecipeForm
{
    [Required(ErrorMessage = "Angiv opskriftens navn.")]
    [StringLength(150, ErrorMessage = "Navnet må højst være 150 tegn.")]
    public string Name { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.RangeAttribute(1, 1000, ErrorMessage = "Antal portioner skal være mellem 1 og 1000.")]
    public int Portions { get; set; } = 1;
}

public sealed class RecipeItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Portions { get; set; }
    public int Revision { get; set; }
    public Guid? CreatedByUserId { get; set; }
    public List<RecipeIngredientItem> Ingredients { get; set; } = [];
    public RecipeNutritionValues TotalNutrition { get; set; } = new();
    public RecipeNutritionValues PerPortionNutrition { get; set; } = new();
}

public sealed class RecipeIngredientItem
{
    public Guid FoodId { get; set; }
    public string FoodNameSnapshot { get; set; } = string.Empty;
    public decimal Grams { get; set; }
    public decimal CaloriesPer100gSnapshot { get; set; }
    public decimal ProteinPer100gSnapshot { get; set; }
    public decimal CarbohydratesPer100gSnapshot { get; set; }
    public decimal FatPer100gSnapshot { get; set; }
    public decimal? FiberPer100gSnapshot { get; set; }
    public RecipeNutritionValues Nutrition { get; set; } = new();
}

public sealed class RecipeNutritionValues
{
    public decimal Calories { get; set; }
    public decimal Protein { get; set; }
    public decimal Carbohydrates { get; set; }
    public decimal Fat { get; set; }
    public decimal Fiber { get; set; }
}

public sealed record NewRecipeIngredientRequest(Guid FoodId, decimal Grams);

public sealed record ChangeRecipeIngredientRequest(decimal Grams);

public sealed record CompleteRecipeIngredientRequest(Guid FoodId, decimal Grams);

public sealed record CompleteRecipeRequest(
    string Name, int Portions, IReadOnlyList<CompleteRecipeIngredientRequest> Ingredients, int? Revision = null);

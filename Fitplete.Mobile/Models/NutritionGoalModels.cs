using System.ComponentModel.DataAnnotations;

namespace Fitplete.Mobile.Models;

public sealed class NutritionGoalItem
{
    public decimal Calories { get; set; }
    public decimal Protein { get; set; }
    public decimal Carbohydrates { get; set; }
    public decimal Fat { get; set; }
    public decimal Fiber { get; set; }
    public bool IsConfigured { get; set; }
}

public sealed class NutritionGoalForm
{
    [System.ComponentModel.DataAnnotations.RangeAttribute(typeof(decimal), "0", "10000", ErrorMessage = "Angiv 0 til 10.000 kcal.")]
    public decimal Calories { get; set; }

    [System.ComponentModel.DataAnnotations.RangeAttribute(typeof(decimal), "0", "1000", ErrorMessage = "Angiv 0 til 1.000 g.")]
    public decimal Protein { get; set; }

    [System.ComponentModel.DataAnnotations.RangeAttribute(typeof(decimal), "0", "1000", ErrorMessage = "Angiv 0 til 1.000 g.")]
    public decimal Carbohydrates { get; set; }

    [System.ComponentModel.DataAnnotations.RangeAttribute(typeof(decimal), "0", "1000", ErrorMessage = "Angiv 0 til 1.000 g.")]
    public decimal Fat { get; set; }

    [System.ComponentModel.DataAnnotations.RangeAttribute(typeof(decimal), "0", "200", ErrorMessage = "Angiv 0 til 200 g.")]
    public decimal Fiber { get; set; }
}

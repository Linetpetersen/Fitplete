using System.ComponentModel.DataAnnotations;

namespace Fitplete.Mobile.Models;

public sealed class FoodItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Brand { get; set; }
    public string DisplayName => string.IsNullOrWhiteSpace(Brand) ? Name : $"{Name} · {Brand}";

    public decimal CaloriesPer100g { get; set; }
    public decimal ProteinPer100g { get; set; }
    public decimal CarbohydratesPer100g { get; set; }
    public decimal FatPer100g { get; set; }
    public decimal? FiberPer100g { get; set; }

    public Guid? CreatedByUserId { get; set; }
}

public sealed class FoodForm
{
    [Required(ErrorMessage = "Angiv et navn.")]
    [StringLength(150, ErrorMessage = "Navnet må højst være 150 tegn.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "Mærket må højst være 100 tegn.")]
    public string? Brand { get; set; }

    [System.ComponentModel.DataAnnotations.RangeAttribute(typeof(decimal), "0", "999999.999", ParseLimitsInInvariantCulture = true, ErrorMessage = "Værdien skal være mellem 0 og 999999,999.")]
    public decimal CaloriesPer100g { get; set; }

    [System.ComponentModel.DataAnnotations.RangeAttribute(typeof(decimal), "0", "999999.999", ParseLimitsInInvariantCulture = true, ErrorMessage = "Værdien skal være mellem 0 og 999999,999.")]
    public decimal ProteinPer100g { get; set; }

    [System.ComponentModel.DataAnnotations.RangeAttribute(typeof(decimal), "0", "999999.999", ParseLimitsInInvariantCulture = true, ErrorMessage = "Værdien skal være mellem 0 og 999999,999.")]
    public decimal CarbohydratesPer100g { get; set; }

    [System.ComponentModel.DataAnnotations.RangeAttribute(typeof(decimal), "0", "999999.999", ParseLimitsInInvariantCulture = true, ErrorMessage = "Værdien skal være mellem 0 og 999999,999.")]
    public decimal FatPer100g { get; set; }

    [System.ComponentModel.DataAnnotations.RangeAttribute(typeof(decimal), "0", "999999.999", ParseLimitsInInvariantCulture = true, ErrorMessage = "Værdien skal være mellem 0 og 999999,999.")]
    public decimal? FiberPer100g { get; set; }
}

public sealed class NutritionResult
{
    public decimal Calories { get; set; }
    public decimal Protein { get; set; }
    public decimal Carbohydrates { get; set; }
    public decimal Fat { get; set; }
    public decimal Fiber { get; set; }
}

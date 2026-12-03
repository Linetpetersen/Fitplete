namespace Fitplete.Domain.Nutrition;

public sealed class Food
{
    public const int MaxDisplayNameLength = 150 + 3 + 100;
    public const decimal MaxNutrientValue = 999999.999m;
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Brand { get; private set; }
    public decimal CaloriesPer100g { get; private set; }
    public decimal ProteinPer100g { get; private set; }
    public decimal CarbohydratesPer100g { get; private set; }
    public decimal FatPer100g { get; private set; }
    public decimal? FiberPer100g { get; private set; }
    public Guid? CreatedByUserId { get; private set; }

    private Food()
    {
    }

    public Food(
        string name,
        decimal caloriesPer100g,
        decimal proteinPer100g,
        decimal carbohydratesPer100g,
        decimal fatPer100g,
        decimal? fiberPer100g,
        Guid? createdByUserId = null,
        string? brand = null)
    {
        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException("Invalid creator ID.", nameof(createdByUserId));
        }

        Id = Guid.NewGuid();
        CreatedByUserId = createdByUserId;

        Update(
            name,
            caloriesPer100g,
            proteinPer100g,
            carbohydratesPer100g,
            fatPer100g,
            fiberPer100g,
            brand);
    }

    public void Update(
        string name,
        decimal caloriesPer100g,
        decimal proteinPer100g,
        decimal carbohydratesPer100g,
        decimal fatPer100g,
        decimal? fiberPer100g)
    {
        Update(
            name,
            caloriesPer100g,
            proteinPer100g,
            carbohydratesPer100g,
            fatPer100g,
            fiberPer100g,
            Brand);
    }

    public void Update(
        string name,
        decimal caloriesPer100g,
        decimal proteinPer100g,
        decimal carbohydratesPer100g,
        decimal fatPer100g,
        decimal? fiberPer100g,
        string? brand)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 150)
        {
            throw new ArgumentException(
                "Food name must contain 1 to 150 characters.", nameof(name));
        }

        if (!string.IsNullOrWhiteSpace(brand) && brand.Trim().Length > 100)
        {
            throw new ArgumentException(
                "Brand must contain no more than 100 characters.", nameof(brand));
        }

        ValidateNutrient(caloriesPer100g, nameof(caloriesPer100g));
        ValidateNutrient(proteinPer100g, nameof(proteinPer100g));
        ValidateNutrient(carbohydratesPer100g, nameof(carbohydratesPer100g));
        ValidateNutrient(fatPer100g, nameof(fatPer100g));
        if (fiberPer100g.HasValue) ValidateNutrient(fiberPer100g.Value, nameof(fiberPer100g));

        Name = name.Trim();
        Brand = string.IsNullOrWhiteSpace(brand) ? null : brand.Trim();
        CaloriesPer100g = caloriesPer100g;
        ProteinPer100g = proteinPer100g;
        CarbohydratesPer100g = carbohydratesPer100g;
        FatPer100g = fatPer100g;
        FiberPer100g = fiberPer100g;
    }

    private static void ValidateNutrient(decimal value, string parameterName)
    {
        if (value < 0m || value > MaxNutrientValue)
            throw new ArgumentOutOfRangeException(parameterName,
                "Næringsværdier skal være mellem 0 og 999.999,999 pr. 100 g.");
        if (decimal.Round(value, 3) != value)
            throw new ArgumentException("Næringsværdier må højst have tre decimaler.", parameterName);
    }

    public NutritionValues CalculateNutrition(decimal grams)
    {
        if (grams < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(grams));
        }

        decimal factor = grams / 100m;

        return new NutritionValues(
            CaloriesPer100g * factor,
            ProteinPer100g * factor,
            CarbohydratesPer100g * factor,
            FatPer100g * factor,
            (FiberPer100g ?? 0m) * factor);
    }

    public string GetDisplayName() => Brand is null ? Name : $"{Name} · {Brand}";
}

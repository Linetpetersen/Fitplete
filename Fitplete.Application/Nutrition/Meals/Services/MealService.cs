using Fitplete.Application.Nutrition.Interfaces;
using Fitplete.Application.Nutrition.Meals.DTOs;
using Fitplete.Application.Nutrition.Meals.Interfaces;
using Fitplete.Domain.Nutrition;
using Fitplete.Domain.Nutrition.Meals;

namespace Fitplete.Application.Nutrition.Meals.Services;

public sealed class MealService
{
    private readonly IMealEntryRepository _entries;
    private readonly IFoodRepository _foods;
    private readonly IRecipeRepository _recipes;

    public MealService(
        IMealEntryRepository entries,
        IFoodRepository foods,
        IRecipeRepository recipes)
    {
        _entries = entries;
        _foods = foods;
        _recipes = recipes;
    }

    public async Task<MealEntryResponse> CreateAsync(
        Guid userId,
        CreateMealEntryRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);
        ArgumentNullException.ThrowIfNull(request);
        ValidateAmountPrecision(request.Amount);

        MealEntry entry;

        switch (request.ItemType)
        {
            case MealItemType.Food:
            {
                Food? food = await _foods.GetByIdAsync(
                    request.SourceId,
                    cancellationToken);

                if (food is null)
                {
                    throw new KeyNotFoundException("Food was not found.");
                }

                entry = MealEntry.CreateForFood(
                    userId,
                    request.Date,
                    request.MealType,
                    food,
                    request.Amount);
                break;
            }
            case MealItemType.Recipe:
            {
                Recipe? recipe = await _recipes.GetByIdAsync(
                    request.SourceId,
                    cancellationToken);

                if (recipe is null)
                {
                    throw new KeyNotFoundException("Recipe was not found.");
                }

                if (recipe.Ingredients.Count == 0)
                {
                    throw new ArgumentException(
                        "A recipe must contain ingredients before it can be planned.");
                }

                entry = MealEntry.CreateForRecipe(
                    userId,
                    request.Date,
                    request.MealType,
                    recipe.Id,
                    recipe.Name,
                    RoundSnapshot(recipe.CalculatePerPortionNutrition()),
                    request.Amount);
                break;
            }
            default:
            {
                throw new ArgumentOutOfRangeException(
                    nameof(request.ItemType),
                    "Unsupported meal item type.");
            }
        }

        entry.SetConsumed(request.IsConsumed);
        await _entries.AddAsync(entry, cancellationToken);

        return ToResponse(entry);
    }

    public async Task<MealEntryResponse?> GetByIdAsync(
        Guid userId,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);

        MealEntry? entry = await _entries.GetByIdForUserAsync(
            id,
            userId,
            cancellationToken);

        if (entry is null)
        {
            return null;
        }

        return ToResponse(entry);
    }

    public async Task<MealDayResponse> GetDayAsync(
        Guid userId,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);
        ValidateDate(date);

        IReadOnlyList<MealEntry> entries = await _entries.GetForDateAsync(
            userId,
            date,
            cancellationToken);

        List<MealEntryResponse> responses = entries
            .OrderBy(entry => entry.MealType)
            .ThenBy(entry => entry.NameSnapshot)
            .Select(ToResponse)
            .ToList();

        NutritionValues planned = SumNutrition(
            entries.Where(entry => !entry.IsConsumed));

        NutritionValues consumed = SumNutrition(
            entries.Where(entry => entry.IsConsumed));

        return new MealDayResponse(date, responses, planned, consumed)
        {
            TotalNutrition = SumNutrition(entries)
        };
    }

    public async Task<IReadOnlyList<MealEntryResponse>> GetRangeAsync(
        Guid userId,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);
        ValidateDate(from);
        ValidateDate(to);

        if (to < from || to.DayNumber - from.DayNumber > 92)
        {
            throw new ArgumentException(
                "The requested date range must contain between 1 and 93 days.");
        }

        IReadOnlyList<MealEntry> entries = await _entries.GetForRangeAsync(
            userId,
            from,
            to,
            cancellationToken);

        return entries
            .OrderBy(entry => entry.Date)
            .ThenBy(entry => entry.MealType)
            .Select(ToResponse)
            .ToList();
    }

    public async Task<MealEntryResponse> UpdateAsync(
        Guid userId,
        Guid id,
        UpdateMealEntryRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);
        ArgumentNullException.ThrowIfNull(request);

        MealEntry entry = await GetRequiredEntryAsync(
            id,
            userId,
            cancellationToken);

        ValidateDate(request.Date);
        if (!Enum.IsDefined(request.MealType))
        {
            throw new ArgumentOutOfRangeException(nameof(request.MealType));
        }
        ValidateAmountPrecision(request.Amount);
        entry.ChangeAmount(request.Amount);
        entry.MoveTo(request.Date, request.MealType);
        entry.SetConsumed(request.IsConsumed);

        await _entries.UpdateAsync(entry, cancellationToken);

        return ToResponse(entry);
    }

    public async Task DeleteAsync(
        Guid userId,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);

        MealEntry entry = await GetRequiredEntryAsync(
            id,
            userId,
            cancellationToken);

        await _entries.DeleteAsync(entry, cancellationToken);
    }

    private async Task<MealEntry> GetRequiredEntryAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken)
    {
        MealEntry? entry = await _entries.GetByIdForUserAsync(
            id,
            userId,
            cancellationToken);

        if (entry is null)
        {
            throw new KeyNotFoundException("Meal entry was not found.");
        }

        return entry;
    }

    private static NutritionValues SumNutrition(IEnumerable<MealEntry> entries)
    {
        decimal calories = 0m;
        decimal protein = 0m;
        decimal carbohydrates = 0m;
        decimal fat = 0m;
        decimal fiber = 0m;

        foreach (MealEntry entry in entries)
        {
            NutritionValues values = entry.CalculateNutrition();
            calories += values.Calories;
            protein += values.Protein;
            carbohydrates += values.Carbohydrates;
            fat += values.Fat;
            fiber += values.Fiber;
        }

        return new NutritionValues(calories, protein, carbohydrates, fat, fiber);
    }

    private static MealEntryResponse ToResponse(MealEntry entry)
    {
        return new MealEntryResponse(
            entry.Id,
            entry.Date,
            entry.MealType,
            entry.ItemType,
            entry.SourceId,
            entry.NameSnapshot,
            entry.Amount,
            entry.IsConsumed,
            entry.CalculateNutrition());
    }

    private static void ValidateUserId(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("A valid user ID is required.", nameof(userId));
        }
    }

    private static void ValidateDate(DateOnly date)
    {
        if (date == default)
        {
            throw new ArgumentException("A valid date is required.", nameof(date));
        }
    }

    private static void ValidateAmountPrecision(decimal amount)
    {
        if (decimal.Round(amount, 3) != amount)
        {
            throw new ArgumentException("Amount may contain at most three decimal places.", nameof(amount));
        }
    }

    // Match decimal(18,6) before saving so POST and subsequent GET calculate identically.
    private static NutritionValues RoundSnapshot(NutritionValues values) => new(
        decimal.Round(values.Calories, 6, MidpointRounding.AwayFromZero),
        decimal.Round(values.Protein, 6, MidpointRounding.AwayFromZero),
        decimal.Round(values.Carbohydrates, 6, MidpointRounding.AwayFromZero),
        decimal.Round(values.Fat, 6, MidpointRounding.AwayFromZero),
        decimal.Round(values.Fiber, 6, MidpointRounding.AwayFromZero));
}

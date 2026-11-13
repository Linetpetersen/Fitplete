using System.Globalization;
using Fitplete.Mobile.Models;

namespace Fitplete.Mobile.Services;

public sealed class NutritionCalendarDataService : ICalendarDataService
{
    private static readonly CultureInfo DanishCulture = new("da-DK");
    private readonly MealApiService _meals;

    public NutritionCalendarDataService(MealApiService meals)
    {
        _meals = meals;
    }

    public async Task<IReadOnlyList<CalendarEntry>> GetEntriesAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<MealEntryItem> meals = await _meals.GetRangeAsync(from, to);
        cancellationToken.ThrowIfCancellationRequested();
        var entries = new List<CalendarEntry>();

        foreach (MealEntryItem meal in meals)
        {
            string amountUnit = meal.ItemType == MobileMealItemType.Food
                ? "g"
                : "portioner";

            string amount = meal.Amount.ToString("0.###", DanishCulture);
            string calories = meal.Nutrition.Calories.ToString("0.#", DanishCulture);

            entries.Add(new CalendarEntry(
                meal.Date,
                CalendarArea.Nutrition,
                $"{MealLabel(meal.MealType)}: {meal.NameSnapshot}",
                $"{amount} {amountUnit} · {calories} kcal"));
        }

        return entries;
    }

    private static string MealLabel(MobileMealType type)
    {
        return type switch
        {
            MobileMealType.Breakfast => "Morgenmad",
            MobileMealType.Lunch => "Frokost",
            MobileMealType.Dinner => "Aftensmad",
            MobileMealType.Snack => "Snack",
            _ => "Måltid"
        };
    }
}

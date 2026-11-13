namespace Fitplete.Mobile.Models;

public enum CalendarArea
{
    Nutrition,
    Training,
    Cycle,
    Habits
}

public sealed record CalendarEntry(
    DateOnly Date,
    CalendarArea Area,
    string Title,
    string? Details = null,
    decimal? Calories = null);

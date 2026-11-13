namespace Fitplete.Mobile.Models;

public enum CalendarArea
{
    Nutrition,
    Training,
    Cycle
}

public sealed record CalendarEntry(
    DateOnly Date,
    CalendarArea Area,
    string Title,
    string? Details = null);

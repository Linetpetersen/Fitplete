namespace Fitplete.Application.Training;

public static class WorkoutLocalTime
{
    public static DateOnly Today() => DateAt(DateTime.UtcNow);

    public static DateOnly DateAt(DateTime utc)
    {
        TimeZoneInfo timezone;
        try
        {
            timezone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");
        }
        catch (TimeZoneNotFoundException)
        {
            timezone = TimeZoneInfo.FindSystemTimeZoneById("Romance Standard Time");
        }

        DateTime local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), timezone);
        return DateOnly.FromDateTime(local);
    }
}

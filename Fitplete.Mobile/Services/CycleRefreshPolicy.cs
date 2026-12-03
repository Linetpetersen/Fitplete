namespace Fitplete.Mobile.Services;

public static class CycleRefreshPolicy
{
    public static DateOnly Today(TimeProvider clock)
    {
        TimeZoneInfo zone;
        try { zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen"); }
        catch (TimeZoneNotFoundException) { zone = TimeZoneInfo.FindSystemTimeZoneById("Romance Standard Time"); }
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);
    }

    public static bool FollowToday(DateOnly selected, DateOnly previousToday, DateOnly today, bool hasChanges) =>
        !hasChanges && selected == previousToday && today > previousToday;
}

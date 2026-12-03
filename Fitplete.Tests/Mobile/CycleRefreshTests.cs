using Fitplete.Mobile.Services;

namespace Fitplete.Tests.Mobile;

[TestFixture]
public sealed class CycleRefreshTests
{
    [TestCase("2026-11-23T22:59:59Z", "2026-11-23")]
    [TestCase("2026-11-23T23:00:00Z", "2026-11-24")]
    [TestCase("2026-07-01T21:59:59Z", "2026-07-01")]
    [TestCase("2026-07-01T22:00:00Z", "2026-07-02")]
    [TestCase("2026-03-29T22:00:00Z", "2026-03-30")]
    [TestCase("2026-10-25T23:00:00Z", "2026-10-26")]
    public void Today_UsesCopenhagenMidnightIncludingDaylightSaving(string instant, string expected)
    {
        Assert.That(CycleRefreshPolicy.Today(new Clock(DateTimeOffset.Parse(instant))), Is.EqualTo(DateOnly.Parse(expected)));
    }

    [TestCase("2026-11-23", "2026-11-23", "2026-11-24", false, true)]
    [TestCase("2026-11-23", "2026-11-23", "2026-11-24", true, false)]
    [TestCase("2026-09-04", "2026-11-23", "2026-11-24", false, false)]
    [TestCase("2026-11-25", "2026-11-23", "2026-11-24", false, false)]
    [TestCase("2026-11-23", "2026-11-23", "2026-11-23", false, false)]
    public void FollowToday_PreservesChosenDatesAndDrafts(string selected, string previous, string today, bool dirty, bool expected)
    {
        Assert.That(CycleRefreshPolicy.FollowToday(DateOnly.Parse(selected), DateOnly.Parse(previous), DateOnly.Parse(today), dirty), Is.EqualTo(expected));
    }

    [Test]
    public void Foreground_DeduplicatesActivationAndResume_AndUnsubscribes()
    {
        var activity = new AppActivityService(); int notifications = 0;
        void Returned() => notifications++;
        activity.ReturnedToForeground += Returned;
        activity.SetForeground(true); activity.SetForeground(true);
        Assert.That(notifications, Is.EqualTo(1));
        activity.SetForeground(false); activity.SetForeground(false);
        Assert.That(activity.IsForeground, Is.False);
        activity.SetForeground(true);
        Assert.That(notifications, Is.EqualTo(2));
        activity.ReturnedToForeground -= Returned;
        activity.SetForeground(false); activity.SetForeground(true);
        Assert.That(notifications, Is.EqualTo(2));
    }

    private sealed class Clock(DateTimeOffset now) : TimeProvider
    { public override DateTimeOffset GetUtcNow() => now; }
}

using Fitplete.Mobile.Models;

namespace Fitplete.Tests.Mobile;

[TestFixture]
public sealed class WorkoutDurationTests
{
    [TestCase(0, "0:00")]
    [TestCase(3900, "1:05")]
    [TestCase(90000, "25:00")]
    public void ElapsedDurationDoesNotWrapAfterAnAppHasBeenClosedForADay(int seconds, string expected)
    {
        Assert.That(WorkoutDuration.Format(seconds), Is.EqualTo(expected));
    }
}

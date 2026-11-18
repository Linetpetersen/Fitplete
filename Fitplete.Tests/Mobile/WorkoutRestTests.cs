using Fitplete.Mobile.Models;

namespace Fitplete.Tests.Mobile;

public sealed class WorkoutRestTests
{
    private static WorkoutSessionExerciseForm Exercise(int count, int rest, int? group = null) => new()
    {
        ExerciseId = Guid.NewGuid(), RestSeconds = rest, SupersetGroup = group,
        Sets = Enumerable.Range(0, count).Select(_ => new WorkoutSessionSetForm()).ToList()
    };

    [Test]
    public void SingleExercise_RestsBetweenSetsButNotAfterLastOrUncheckedSet()
    {
        var exercise = Exercise(2, 90);
        Assert.That(WorkoutRest.AfterCompletedSet([exercise], exercise, exercise.Sets[0]), Is.Null);
        exercise.Sets[0].IsCompleted = true;
        Assert.That(WorkoutRest.AfterCompletedSet([exercise], exercise, exercise.Sets[0]), Is.EqualTo(90));
        exercise.Sets[1].IsCompleted = true;
        Assert.That(WorkoutRest.AfterCompletedSet([exercise], exercise, exercise.Sets[1]), Is.Null);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Superset_WaitsForWholeRoundAndUsesLongestRestInEitherOrder(bool reverse)
    {
        var a = Exercise(2, 90, 1);
        var b = Exercise(2, 150, 1);
        WorkoutSessionExerciseForm first = reverse ? b : a, second = reverse ? a : b;
        first.Sets[0].IsCompleted = true;
        Assert.That(WorkoutRest.AfterCompletedSet([a, b], first, first.Sets[0]), Is.Null);
        second.Sets[0].IsCompleted = true;
        Assert.That(WorkoutRest.AfterCompletedSet([a, b], second, second.Sets[0]), Is.EqualTo(150));
        first.Sets[1].IsCompleted = second.Sets[1].IsCompleted = true;
        Assert.That(WorkoutRest.AfterCompletedSet([a, b], second, second.Sets[1]), Is.Null);
    }

    [Test]
    public void Superset_WithUnequalSets_StillRestsBeforeRemainingWork()
    {
        var a = Exercise(4, 90, 1);
        var b = Exercise(2, 180, 1);
        a.Sets[1].IsCompleted = b.Sets[1].IsCompleted = true;
        Assert.That(WorkoutRest.AfterCompletedSet([a, b], b, b.Sets[1]), Is.EqualTo(180));
        a.Sets[2].IsCompleted = true;
        Assert.That(WorkoutRest.AfterCompletedSet([a, b], a, a.Sets[2]), Is.EqualTo(180));
        a.Sets[3].IsCompleted = true;
        Assert.That(WorkoutRest.AfterCompletedSet([a, b], a, a.Sets[3]), Is.Null);
    }

    [TestCase("2026-01-01T23:30:00Z", "2026-01-02", 0)]
    [TestCase("2026-07-01T22:30:00Z", "2026-07-02", 0)]
    [TestCase("2026-11-18T14:15:00Z", "2026-11-18", 15)]
    public void DisplayedStartAndServerCalendarDate_UseCopenhagenIncludingDaylightSaving(
        string utcText, string dateText, int localHour)
    {
        DateTime utc = DateTime.Parse(utcText, null, System.Globalization.DateTimeStyles.AdjustToUniversal);
        DateTime local = WorkoutStartTime.InDenmark(utc);
        Assert.That(local.Hour, Is.EqualTo(localHour));
        Assert.That(DateOnly.FromDateTime(local), Is.EqualTo(DateOnly.Parse(dateText)));
        Assert.That(Fitplete.Application.Training.WorkoutLocalTime.DateAt(utc), Is.EqualTo(DateOnly.FromDateTime(local)));
    }
}

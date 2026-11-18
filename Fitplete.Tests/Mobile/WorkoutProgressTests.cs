using Fitplete.Mobile.Models;

namespace Fitplete.Tests.Mobile;

[TestFixture]
public sealed class WorkoutProgressTests
{
    [TestCase(65, 8, 65, 82.3, false)]
    [TestCase(65, 9, 65, 82.3, true)]
    [TestCase(66, 13, 65, 100, true)]
    [TestCase(65, 13, 65, 82.3, false)]
    public void RecordsCompareDisplayedPrecisionAndRespectRepLimit(
        decimal weight, int reps, decimal bestWeight, decimal bestEstimate, bool expected)
    {
        var exercise = new WorkoutSessionExerciseForm { Sets = [new WorkoutSessionSetForm {
            WeightKg = weight, Repetitions = reps, IsCompleted = true }] };
        var progress = new WorkoutExerciseProgressItem { BestWeightKg = bestWeight, BestEstimatedOneRepMaxKg = bestEstimate };
        Assert.That(WorkoutProgress.HasNewRecord(exercise, progress), Is.EqualTo(expected));
    }

    [TestCase(WorkoutSetKind.Warmup)]
    [TestCase(WorkoutSetKind.Drop)]
    [TestCase(WorkoutSetKind.Superset)]
    public void IncomparableSetTypesCannotClaimARecord(WorkoutSetKind kind)
    {
        var exercise = new WorkoutSessionExerciseForm { Sets = [new WorkoutSessionSetForm {
            WeightKg = 100, Repetitions = 10, SetType = kind, IsCompleted = true }] };
        Assert.That(WorkoutProgress.HasNewRecord(exercise, new WorkoutExerciseProgressItem()), Is.False);
    }
}

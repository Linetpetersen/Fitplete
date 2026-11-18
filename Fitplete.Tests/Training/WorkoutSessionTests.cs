using Fitplete.Domain.Training;
using NUnit.Framework;

namespace Fitplete.Tests.Training;

[TestFixture]
public sealed class WorkoutSessionTests
{
    private static WorkoutSessionExerciseInput BuildExercise(Guid exerciseId, bool completed = false)
    {
        return new WorkoutSessionExerciseInput(exerciseId, "Bench Press", MuscleGroup.Chest,
            EquipmentType.Barbell, null,
            [new WorkoutSessionSetInput(8, 60m, WorkoutSetType.Normal, completed)]);
    }

    [Test]
    public void Superset_MustHaveAtLeastTwoMembers()
    {
        var session = new WorkoutSession(Guid.NewGuid(), new DateOnly(2026, 11, 17), "Upper Body");
        Guid exercise = Guid.NewGuid();
        Assert.Throws<ArgumentException>(() => session.ReplaceExercises([
            BuildExercise(exercise) with { SupersetGroup = 1 }
        ]));

        session.ReplaceExercises([
            BuildExercise(exercise) with { SupersetGroup = 1 },
            BuildExercise(Guid.NewGuid()) with { SupersetGroup = 1 }
        ]);
        Assert.That(session.Exercises.All(item => item.SupersetGroup == 1), Is.True);
    }

    [Test]
    public void NewWorkout_StartsEmptyAndInProgress()
    {
        var session = new WorkoutSession(Guid.NewGuid(), new DateOnly(2026, 11, 17), "Upper Body");

        Assert.That(session.Status, Is.EqualTo(WorkoutSessionStatus.InProgress));
        Assert.That(session.Revision, Is.EqualTo(1));
        Assert.That(session.Exercises, Is.Empty);
    }

    [Test]
    public void CompleteSet_RequiresRepetitions()
    {
        Assert.Throws<ArgumentException>(() => WorkoutSessionSet.Validate(
            new WorkoutSessionSetInput(null, 60m, WorkoutSetType.Normal, true)));
    }

    [Test]
    public void Set_RejectsInvalidWeightAndRepetitions()
    {
        Assert.Throws<ArgumentException>(() => WorkoutSessionSet.Validate(
            new WorkoutSessionSetInput(8, -1m, WorkoutSetType.Normal, true)));
        Assert.Throws<ArgumentException>(() => WorkoutSessionSet.Validate(
            new WorkoutSessionSetInput(1001, 60m, WorkoutSetType.Normal, true)));
    }

    [Test]
    public void CompletedWorkout_CanBeCorrectedWithoutChangingCompletionTime()
    {
        Guid owner = Guid.NewGuid();
        Guid exerciseId = Guid.NewGuid();
        var session = new WorkoutSession(owner, new DateOnly(2026, 11, 17), "Upper Body");
        session.ReplaceExercises([BuildExercise(exerciseId, true)]);
        session.Finish();
        DateTime completedAt = session.CompletedAtUtc!.Value;
        Guid originalSet = session.Exercises.Single().Sets.Single().Id;

        session.EditCompleted("Upper Body – corrected", "Fixed", new DateOnly(2026, 11, 16),
            [new WorkoutSessionExerciseInput(exerciseId, "Should not replace snapshot",
                MuscleGroup.Back, EquipmentType.Cable, null,
                [new WorkoutSessionSetInput(10, 65m, WorkoutSetType.Normal, true)])]);

        Assert.That(session.Status, Is.EqualTo(WorkoutSessionStatus.Completed));
        Assert.That(session.CompletedAtUtc, Is.EqualTo(completedAt));
        Assert.That(session.Exercises.Single().Sets.Single().Id, Is.EqualTo(originalSet));
        Assert.That(session.Exercises.Single().ExerciseNameSnapshot, Is.EqualTo("Bench Press"));
        Assert.That(session.Exercises.Single().Sets.Single().WeightKg, Is.EqualTo(65m));
        Assert.That(session.Revision, Is.EqualTo(3));
    }

    [Test]
    public void RepeatCompletedWorkout_CopiesSetsButDoesNotModifyOriginal()
    {
        Guid owner = Guid.NewGuid();
        var previous = new WorkoutSession(owner, new DateOnly(2026, 11, 17), "Upper Body");
        previous.ReplaceExercises([BuildExercise(Guid.NewGuid(), true)]);
        previous.Finish();

        WorkoutSession repeated = WorkoutSession.FromCompleted(owner,
            new DateOnly(2026, 11, 19), previous);

        Assert.That(repeated.Status, Is.EqualTo(WorkoutSessionStatus.InProgress));
        Assert.That(repeated.WorkoutTemplateId, Is.Null);
        Assert.That(repeated.Exercises.Single().Sets.Single().IsCompleted, Is.False);
        Assert.That(repeated.Exercises.Single().Sets.Single().WeightKg, Is.EqualTo(60m));
        Assert.That(previous.Exercises.Single().Sets.Single().IsCompleted, Is.True);
        Assert.That(repeated.Id, Is.Not.EqualTo(previous.Id));
        Assert.Throws<UnauthorizedAccessException>(() => WorkoutSession.FromCompleted(
            Guid.NewGuid(), new DateOnly(2026, 11, 19), previous));
    }

    [Test]
    public void Set_SupportsSupersetType()
    {
        Assert.DoesNotThrow(() => WorkoutSessionSet.Validate(
            new WorkoutSessionSetInput(8, 60m, WorkoutSetType.Superset, true)));
    }

    [Test]
    public void Finish_RequiresAtLeastOneCompletedSet()
    {
        var session = new WorkoutSession(Guid.NewGuid(), new DateOnly(2026, 11, 17), "Test");
        session.ReplaceExercises([BuildExercise(Guid.NewGuid())]);

        Assert.Throws<ArgumentException>(() => session.Finish());
        Assert.That(session.Status, Is.EqualTo(WorkoutSessionStatus.InProgress));
    }

    [Test]
    public void FinishedWorkout_CannotBeEdited()
    {
        var session = new WorkoutSession(Guid.NewGuid(), new DateOnly(2026, 11, 17), "Test");
        session.ReplaceExercises([BuildExercise(Guid.NewGuid(), true)]);
        session.Finish();

        Assert.Throws<InvalidOperationException>(() => session.Update(
            "Updated", null, new DateOnly(2026, 11, 17), null, []));
        Assert.That(session.CompletedAtUtc, Is.Not.Null);
    }

    [Test]
    public void Update_KeepsExistingExerciseAndSetIdentity()
    {
        Guid exerciseId = Guid.NewGuid();
        var session = new WorkoutSession(Guid.NewGuid(), new DateOnly(2026, 11, 17), "Test");
        session.ReplaceExercises([BuildExercise(exerciseId)]);
        Guid beforeExercise = session.Exercises.Single().Id;
        Guid beforeSet = session.Exercises.Single().Sets.Single().Id;

        session.Update("Updated", null, new DateOnly(2026, 11, 17), null,
            [new WorkoutSessionExerciseInput(exerciseId, "Changed name", MuscleGroup.Back,
                EquipmentType.Cable, null,
                [new WorkoutSessionSetInput(9, 61m, WorkoutSetType.Warmup, true)])]);

        Assert.That(session.Revision, Is.EqualTo(2));
        Assert.That(session.Exercises.Single().Id, Is.EqualTo(beforeExercise));
        Assert.That(session.Exercises.Single().Sets.Single().Id, Is.EqualTo(beforeSet));
        Assert.That(session.Exercises.Single().ExerciseNameSnapshot, Is.EqualTo("Bench Press"));
        Assert.That(session.Exercises.Single().Sets.Single().Repetitions, Is.EqualTo(9));
    }

    [Test]
    public void Set_RejectsWeightPrecisionTheDatabaseCannotPreserve()
    {
        Assert.Throws<ArgumentException>(() => WorkoutSessionSet.Validate(
            new WorkoutSessionSetInput(8, 62.125m, WorkoutSetType.Normal, false)));
    }

    [Test]
    public void InvalidLastExerciseLeavesDetailsAndEarlierSetsUnchanged()
    {
        Guid exerciseId = Guid.NewGuid();
        var session = new WorkoutSession(Guid.NewGuid(), new DateOnly(2026, 11, 17), "Original", "Original note");
        session.ReplaceExercises([BuildExercise(exerciseId)]);
        var first = new WorkoutSessionExerciseInput(exerciseId, "Bench", MuscleGroup.Chest, EquipmentType.Barbell,
            "Changed", [new WorkoutSessionSetInput(12, 80, WorkoutSetType.Normal, true)]);
        var invalid = new WorkoutSessionExerciseInput(Guid.NewGuid(), "Bad", MuscleGroup.Back, EquipmentType.Cable,
            null, [new WorkoutSessionSetInput(1001, 20, WorkoutSetType.Normal, false)]);
        Assert.Throws<ArgumentException>(() => session.Update("Must not persist", "Changed", new DateOnly(2026, 11, 20), null, [first, invalid]));
        Assert.That(session.Title, Is.EqualTo("Original"));
        Assert.That(session.Notes, Is.EqualTo("Original note"));
        Assert.That(session.WorkoutDate, Is.EqualTo(new DateOnly(2026, 11, 17)));
        Assert.That(session.Revision, Is.EqualTo(1));
        Assert.That(session.Exercises.Single().Sets.Single().Repetitions, Is.EqualTo(8));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void InvalidCompletedCorrectionLeavesTheWholeAggregateUnchanged(bool missingCompletedSet)
    {
        Guid exerciseId = Guid.NewGuid();
        var session = new WorkoutSession(Guid.NewGuid(), new DateOnly(2026, 11, 17), "Original", "Original note");
        session.ReplaceExercises([BuildExercise(exerciseId, true)]);
        session.Finish();
        int revision = session.Revision;
        DateTime? completed = session.CompletedAtUtc;
        var changed = new WorkoutSessionExerciseInput(exerciseId, "Changed", MuscleGroup.Chest, EquipmentType.Barbell,
            "Changed", [new WorkoutSessionSetInput(12, 80, WorkoutSetType.Failure, !missingCompletedSet)]);
        var invalid = new WorkoutSessionExerciseInput(Guid.NewGuid(), "Invalid", MuscleGroup.Chest, EquipmentType.Barbell,
            null, [new WorkoutSessionSetInput(1001, 20, WorkoutSetType.Normal, false)]);
        Assert.Throws<ArgumentException>(() => session.EditCompleted("Changed", null, new DateOnly(2026, 11, 16),
            missingCompletedSet ? [changed] : [changed, invalid]));
        Assert.That(session.Title, Is.EqualTo("Original"));
        Assert.That(session.Notes, Is.EqualTo("Original note"));
        Assert.That(session.WorkoutDate, Is.EqualTo(new DateOnly(2026, 11, 17)));
        Assert.That(session.Revision, Is.EqualTo(revision));
        Assert.That(session.CompletedAtUtc, Is.EqualTo(completed));
        Assert.That(session.Exercises.Single().Sets.Single().WeightKg, Is.EqualTo(60));
    }

    [Test]
    public void LegacyRpeIsPreservedWhenExistingSetIsCorrectedButNotCopiedToNewWorkout()
    {
        Guid owner = Guid.NewGuid(), exerciseId = Guid.NewGuid();
        var session = new WorkoutSession(owner, new DateOnly(2026, 11, 17), "Legacy");
        session.ReplaceExercises([BuildExercise(exerciseId, true)]);
        typeof(WorkoutSessionSet).GetProperty(nameof(WorkoutSessionSet.Rpe))!.SetValue(session.Exercises.Single().Sets.Single(), 8.5m);
        session.Finish();
        session.EditCompleted("Legacy edited", null, session.WorkoutDate, [BuildExercise(exerciseId, true)]);
        Assert.That(session.Exercises.Single().Sets.Single().Rpe, Is.EqualTo(8.5m));
        var repeated = WorkoutSession.FromCompleted(owner, session.WorkoutDate.AddDays(1), session);
        Assert.That(repeated.Exercises.Single().Sets.Single().Rpe, Is.Null);
    }

    [Test]
    public void Update_DuplicateExercise_IsRejected()
    {
        Guid id = Guid.NewGuid();
        var session = new WorkoutSession(Guid.NewGuid(), new DateOnly(2026, 11, 17), "Test");

        Assert.Throws<ArgumentException>(() => session.ReplaceExercises(
            [BuildExercise(id), BuildExercise(id)]));
    }
}

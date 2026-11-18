using Fitplete.Domain.Training;
using NUnit.Framework;

namespace Fitplete.Tests.Training;

[TestFixture]
public sealed class WorkoutTemplateTests
{
    [TestCase(WorkoutSetType.Normal)]
    [TestCase(WorkoutSetType.Failure)]
    [TestCase(WorkoutSetType.Drop)]
    [TestCase(WorkoutSetType.Superset)]
    [TestCase(WorkoutSetType.Warmup)]
    public void PlannedSetType_SurvivesCopyStartAndCompletedSessionUpdate(WorkoutSetType kind)
    {
        Guid owner = Guid.NewGuid();
        var template = new WorkoutTemplate(owner, "Push");
        template.ReplaceExercises([new WorkoutTemplateExercise(template.Id, Guid.NewGuid(),
            "Bench Press", MuscleGroup.Chest, EquipmentType.Barbell, 0, [(8, 62.5m, kind)])]);

        WorkoutTemplate copy = template.Duplicate();
        WorkoutSession session = WorkoutSession.FromTemplate(owner, new DateOnly(2026, 11, 17), copy);
        WorkoutSessionExercise exercise = session.Exercises.Single();
        Assert.That(copy.Exercises.Single().Sets.Single().SetType, Is.EqualTo(kind));
        Assert.That(exercise.Sets.Single().SetType, Is.EqualTo(kind));
        Assert.That(exercise.Sets.Single().IsCompleted, Is.False);

        session.Update(session.Title, null, session.WorkoutDate, null,
            [new WorkoutSessionExerciseInput(exercise.ExerciseId, exercise.ExerciseNameSnapshot,
                exercise.MuscleGroupSnapshot, exercise.EquipmentSnapshot, null,
                [new WorkoutSessionSetInput(9, 65m, kind, true)])]);
        session.Finish();
        copy.UpdateFromCompletedSession(session);
        Assert.That(copy.Exercises.Single().Sets.Single().SetType, Is.EqualTo(kind));
        Assert.That(copy.Exercises.Single().Sets.Single().TargetWeightKg, Is.EqualTo(65m));
        Assert.That(template.Exercises.Single().Sets.Single().TargetWeightKg, Is.EqualTo(62.5m));
    }

    [Test]
    public void TemplateRevision_StartsAtOneAndIncrementsOnlyWhenRequested()
    {
        var template = new WorkoutTemplate(Guid.NewGuid(), "Upper Body");
        Assert.That(template.Revision, Is.EqualTo(1));

        template.UpdateDetails("Upper Body Updated", null);
        Assert.That(template.Revision, Is.EqualTo(1));

        template.IncrementRevision();
        Assert.That(template.Revision, Is.EqualTo(2));
    }

    [Test]
    public void PlannedSet_DefaultsToNormalAndRejectsUndefinedTypes()
    {
        Assert.That(new WorkoutTemplateSet(Guid.NewGuid(), 0, 8, null).SetType,
            Is.EqualTo(WorkoutSetType.Normal));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new WorkoutTemplateSet(Guid.NewGuid(), 0, 8, null, (WorkoutSetType)0));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new WorkoutTemplateSet(Guid.NewGuid(), 0, 8, null, (WorkoutSetType)999));
    }

    [Test]
    public void Superset_RequiresTwoExercisesAndSurvivesDuplication()
    {
        Guid owner = Guid.NewGuid();
        var template = new WorkoutTemplate(owner, "Upper Body");
        var first = new WorkoutTemplateExercise(template.Id, Guid.NewGuid(), "Bench Press",
            MuscleGroup.Chest, EquipmentType.Barbell, 0, [(8, 70m)], 1);
        var second = new WorkoutTemplateExercise(template.Id, Guid.NewGuid(), "Cable Row",
            MuscleGroup.Back, EquipmentType.Cable, 1, [(10, 50m)], 1);

        Assert.Throws<ArgumentException>(() => template.ReplaceExercises([first]));
        template.ReplaceExercises([first, second]);
        WorkoutTemplate copy = template.Duplicate();

        Assert.That(copy.Exercises.Count, Is.EqualTo(2));
        Assert.That(copy.Exercises.All(exercise => exercise.SupersetGroup == 1), Is.True);
    }

    [Test]
    public void CompletedSession_UpdatesTemplateTargetsButNotTheSession()
    {
        Guid owner = Guid.NewGuid();
        var template = new WorkoutTemplate(owner, "Upper Body");
        Guid firstId = Guid.NewGuid();
        Guid secondId = Guid.NewGuid();
        template.ReplaceExercises([
            new WorkoutTemplateExercise(template.Id, firstId, "Bench Press", MuscleGroup.Chest,
                EquipmentType.Barbell, 0, [(8, 60m)], 1),
            new WorkoutTemplateExercise(template.Id, secondId, "Cable Row", MuscleGroup.Back,
                EquipmentType.Cable, 1, [(10, 40m)], 1)
        ]);

        WorkoutSession session = WorkoutSession.FromTemplate(owner, new DateOnly(2026, 11, 17), template);
        session.Update("Upper Body V2", null, session.WorkoutDate, null, [
            new WorkoutSessionExerciseInput(firstId, "Bench Press", MuscleGroup.Chest,
                EquipmentType.Barbell, null, [new WorkoutSessionSetInput(9, 70m, WorkoutSetType.Normal, true)], 1),
            new WorkoutSessionExerciseInput(secondId, "Cable Row", MuscleGroup.Back,
                EquipmentType.Cable, null, [new WorkoutSessionSetInput(11, 50m, WorkoutSetType.Normal, true)], 1)
        ]);
        session.Finish();
        template.UpdateFromCompletedSession(session);

        Assert.That(template.Title, Is.EqualTo("Upper Body V2"));
        Assert.That(template.Exercises.All(exercise => exercise.SupersetGroup == 1), Is.True);
        Assert.That(template.Exercises.First(exercise => exercise.ExerciseId == firstId)
            .Sets.Single().TargetWeightKg, Is.EqualTo(70m));
        Assert.That(session.Exercises.First(exercise => exercise.ExerciseId == firstId)
            .Sets.Single().WeightKg, Is.EqualTo(70m));
        WorkoutSession next = WorkoutSession.FromTemplate(owner, session.WorkoutDate.AddDays(2), template);
        Assert.That(next.Exercises.All(exercise => exercise.SupersetGroup == 1), Is.True);
        Assert.That(next.Exercises.First(exercise => exercise.ExerciseId == secondId)
            .Sets.Single().Repetitions, Is.EqualTo(11));
    }

    [Test]
    public void Constructor_RequiresTitleAndOwner()
    {
        Assert.Throws<ArgumentException>(() => new WorkoutTemplate(Guid.Empty, "Upper Body"));
        Assert.Throws<ArgumentException>(() => new WorkoutTemplate(Guid.NewGuid(), "  "));
    }

    [Test]
    public void ReplaceExercises_RequiresAtLeastOneExercise()
    {
        var template = new WorkoutTemplate(Guid.NewGuid(), "Upper Body");
        Assert.Throws<ArgumentException>(() => template.ReplaceExercises([]));
    }

    [Test]
    public void Duplicate_CreatesIndependentIdsAndPreservesTargets()
    {
        var template = new WorkoutTemplate(Guid.NewGuid(), "Upper Body");
        Guid exerciseId = Guid.NewGuid();
        var exercise = new WorkoutTemplateExercise(
            template.Id, exerciseId, "Bench Press", MuscleGroup.Chest,
            EquipmentType.Barbell, 0, [(8, 65m), (10, null)]);
        template.ReplaceExercises([exercise]);

        WorkoutTemplate copy = template.Duplicate();
        WorkoutTemplateExercise clonedExercise = copy.Exercises.Single();

        Assert.That(copy.Id, Is.Not.EqualTo(template.Id));
        Assert.That(copy.UserId, Is.EqualTo(template.UserId));
        Assert.That(copy.Title, Does.Contain("kopi"));
        Assert.That(clonedExercise.Id, Is.Not.EqualTo(exercise.Id));
        Assert.That(clonedExercise.ExerciseId, Is.EqualTo(exerciseId));
        Assert.That(clonedExercise.Sets.Select(set => set.TargetRepetitions),
            Is.EqualTo(new[] { 8, 10 }));
        Assert.That(clonedExercise.Sets.First().Id, Is.Not.EqualTo(exercise.Sets.First().Id));
    }

    [Test]
    public void PlannedSet_RejectsPrecisionTheDatabaseCannotPreserve()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new WorkoutTemplateSet(Guid.NewGuid(), 0, 8, 62.125m));
        Assert.DoesNotThrow(() => new WorkoutTemplateSet(Guid.NewGuid(), 0, 8, 62.25m));
    }

    [Test]
    public void PlannedSet_RejectsInvalidWeightAndRepetitions()
    {
        Guid exerciseId = Guid.NewGuid();
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new WorkoutTemplateSet(exerciseId, 0, 0, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new WorkoutTemplateSet(exerciseId, 0, 10, -1));
        Assert.DoesNotThrow(() => new WorkoutTemplateSet(exerciseId, 0, 12, null));
    }
}

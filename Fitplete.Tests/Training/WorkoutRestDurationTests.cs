using Fitplete.Domain.Training;
using NUnit.Framework;

namespace Fitplete.Tests.Training;

[TestFixture]
public sealed class WorkoutRestDurationTests
{
    [TestCase(30)]
    [TestCase(60)]
    [TestCase(90)]
    [TestCase(120)]
    [TestCase(150)]
    [TestCase(180)]
    [TestCase(210)]
    [TestCase(240)]
    public void ValidRestDurations_AreAccepted(int seconds)
    {
        Assert.That(WorkoutRestDuration.IsValid(seconds), Is.True);
    }

    [TestCase(0)]
    [TestCase(29)]
    [TestCase(45)]
    [TestCase(241)]
    [TestCase(270)]
    public void InvalidRestDurations_AreRejected(int seconds)
    {
        Assert.That(WorkoutRestDuration.IsValid(seconds), Is.False);
    }

    [Test]
    public void TemplateRestSeconds_SurviveCopyStartAndRepeat()
    {
        Guid userId = Guid.NewGuid();
        Guid exerciseId = Guid.NewGuid();
        var template = new WorkoutTemplate(userId, "Upper Body");
        template.ReplaceExercises([
            new WorkoutTemplateExercise(template.Id, exerciseId, "Bench Press", MuscleGroup.Chest,
                EquipmentType.Barbell, 0, [(8, 60m)], null, 210)
        ]);

        WorkoutTemplate copy = template.Duplicate();
        WorkoutSession session = WorkoutSession.FromTemplate(userId,
            new DateOnly(2026, 11, 18), copy);

        Assert.That(copy.Exercises.Single().RestSeconds, Is.EqualTo(210));
        Assert.That(session.Exercises.Single().RestSeconds, Is.EqualTo(210));

        session.Update(session.Title, null, session.WorkoutDate, null,
            [new WorkoutSessionExerciseInput(exerciseId, "Bench Press", MuscleGroup.Chest,
                EquipmentType.Barbell, null,
                [new WorkoutSessionSetInput(8, 60m, WorkoutSetType.Normal, true)], null, 150)]);
        session.Finish();

        WorkoutSession repeated = WorkoutSession.FromCompleted(userId,
            new DateOnly(2026, 11, 19), session);
        Assert.That(repeated.Exercises.Single().RestSeconds, Is.EqualTo(150));

        copy.UpdateFromCompletedSession(session);
        Assert.That(copy.Exercises.Single().RestSeconds, Is.EqualTo(150));
        Assert.That(template.Exercises.Single().RestSeconds, Is.EqualTo(210));
    }

    [Test]
    public void Session_RejectsTimerForAnUnrelatedExercise()
    {
        Guid userId = Guid.NewGuid();
        Guid exerciseId = Guid.NewGuid();
        var session = new WorkoutSession(userId, new DateOnly(2026, 11, 18), "Upper Body");
        var exercise = new WorkoutSessionExerciseInput(exerciseId, "Bench Press",
            MuscleGroup.Chest, EquipmentType.Barbell, null,
            [new WorkoutSessionSetInput(8, 60m, WorkoutSetType.Normal, false)]);

        Assert.Throws<ArgumentException>(() => session.Update(session.Title, null,
            session.WorkoutDate, DateTime.UtcNow.AddSeconds(120), [exercise], Guid.NewGuid()));
        Assert.That(session.Exercises, Is.Empty);
    }

    [Test]
    public void Session_TiesActiveRestTimerToTheChosenExercise()
    {
        Guid userId = Guid.NewGuid();
        Guid exerciseId = Guid.NewGuid();
        var session = new WorkoutSession(userId, new DateOnly(2026, 11, 18), "Upper Body");
        var exercise = new WorkoutSessionExerciseInput(exerciseId, "Bench Press",
            MuscleGroup.Chest, EquipmentType.Barbell, null,
            [new WorkoutSessionSetInput(8, 60m, WorkoutSetType.Normal, false)], null, 90);
        DateTime endsAt = DateTime.UtcNow.AddSeconds(90);
        session.Update(session.Title, null, session.WorkoutDate, endsAt, [exercise], exerciseId);

        Assert.That(session.RestExerciseId, Is.EqualTo(exerciseId));
        Assert.That(session.RestEndsAtUtc, Is.EqualTo(endsAt));
        Assert.That(session.Exercises.Single().RestSeconds, Is.EqualTo(90));

        session.Update(session.Title, null, session.WorkoutDate, null, [exercise]);
        Assert.That(session.RestExerciseId, Is.Null);
    }

    [Test]
    public void Exercise_RejectsUnsupportedRestDuration()
    {
        var input = new WorkoutSessionExerciseInput(Guid.NewGuid(), "Bench Press",
            MuscleGroup.Chest, EquipmentType.Barbell, null,
            [new WorkoutSessionSetInput(8, 60m, WorkoutSetType.Normal, false)], null, 45);

        Assert.Throws<ArgumentOutOfRangeException>(() => WorkoutSessionExercise.ValidateInput(input));
    }
}

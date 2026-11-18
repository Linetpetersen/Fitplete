using Fitplete.Domain.Training;
using NUnit.Framework;

namespace Fitplete.Tests.Training;

[TestFixture]
public sealed class ExerciseTests
{
    [Test]
    public void NewExercise_ValidValues_AreTrimmedAndAssigned()
    {
        Guid owner = Guid.NewGuid();
        var exercise = new Exercise("  Cable Row  ", MuscleGroup.Back, EquipmentType.Cable, owner, "  Keep elbows close  ");

        Assert.Multiple(() =>
        {
            Assert.That(exercise.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(exercise.CreatedByUserId, Is.EqualTo(owner));
            Assert.That(exercise.Name, Is.EqualTo("Cable Row"));
            Assert.That(exercise.Notes, Is.EqualTo("Keep elbows close"));
        });
    }

    [TestCase("")]
    [TestCase(" ")]
    public void NewExercise_BlankName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() =>
            new Exercise(name, MuscleGroup.Back, EquipmentType.Cable, Guid.NewGuid()));
    }

    [Test]
    public void NewExercise_ExcessiveName_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new Exercise(new string('X', 151), MuscleGroup.Back, EquipmentType.Cable, Guid.NewGuid()));
    }

    [Test]
    public void NewExercise_InvalidOwner_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new Exercise("Squat", MuscleGroup.Quadriceps, EquipmentType.Barbell, Guid.Empty));
    }

    [Test]
    public void Update_InvalidEnums_Throws()
    {
        var exercise = new Exercise("Squat", MuscleGroup.Quadriceps, EquipmentType.Barbell, Guid.NewGuid());

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            exercise.Update("Squat", (MuscleGroup)999, EquipmentType.Barbell, null));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            exercise.Update("Squat", MuscleGroup.Quadriceps, (EquipmentType)999, null));
    }

    [Test]
    public void Update_ExcessiveNotes_PreservesPreviousValues()
    {
        var exercise = new Exercise("Row", MuscleGroup.Back, EquipmentType.Cable, Guid.NewGuid(), "Original");
        Assert.Throws<ArgumentException>(() => exercise.Update("Changed", MuscleGroup.Back, EquipmentType.Cable, new string('X', 501)));
        Assert.That(exercise.Name, Is.EqualTo("Row"));
        Assert.That(exercise.Notes, Is.EqualTo("Original"));
    }

    [Test]
    public void Update_ChangesNameGroupEquipmentAndNotes()
    {
        var exercise = new Exercise("Squat", MuscleGroup.Quadriceps, EquipmentType.Barbell, Guid.NewGuid());
        exercise.Update("Goblet Squat", MuscleGroup.Quadriceps, EquipmentType.Kettlebell, "New notes");

        Assert.Multiple(() =>
        {
            Assert.That(exercise.Name, Is.EqualTo("Goblet Squat"));
            Assert.That(exercise.Equipment, Is.EqualTo(EquipmentType.Kettlebell));
            Assert.That(exercise.Notes, Is.EqualTo("New notes"));
        });
    }
}

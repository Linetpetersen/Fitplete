using Fitplete.Domain.Training;
using Fitplete.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Fitplete.Tests.Training;

[TestFixture]
public sealed class WorkoutRestMappingTests
{
    [Test]
    public void RestSettings_AreStoredOnExercisesAndActiveSession()
    {
        var options = new DbContextOptionsBuilder<FitpleteDbContext>()
            .UseSqlServer("Server=(local);Database=Fitplete_ModelInspection_Only;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        using var context = new FitpleteDbContext(options);

        var session = context.Model.FindEntityType(typeof(WorkoutSession));
        var sessionExercise = context.Model.FindEntityType(typeof(WorkoutSessionExercise));
        var templateExercise = context.Model.FindEntityType(typeof(WorkoutTemplateExercise));

        Assert.That(session?.FindProperty(nameof(WorkoutSession.RestExerciseId)), Is.Not.Null);
        Assert.That(sessionExercise?.FindProperty(nameof(WorkoutSessionExercise.RestSeconds)), Is.Not.Null);
        Assert.That(templateExercise?.FindProperty(nameof(WorkoutTemplateExercise.RestSeconds)), Is.Not.Null);
        Assert.That(sessionExercise!.FindProperty(nameof(WorkoutSessionExercise.RestSeconds))!.IsNullable, Is.False);
        Assert.That(templateExercise!.FindProperty(nameof(WorkoutTemplateExercise.RestSeconds))!.IsNullable, Is.False);
    }
}

using Fitplete.Domain.Training;
using Fitplete.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Fitplete.Tests.Training;

[TestFixture]
public sealed class WorkoutTemplateConcurrencyMappingTests
{
    [Test]
    public void WorkoutTemplateRevision_IsConfiguredAsConcurrencyToken()
    {
        var options = new DbContextOptionsBuilder<FitpleteDbContext>()
            .UseSqlServer("Server=(local);Database=Fitplete_ModelInspection_Only;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        using var context = new FitpleteDbContext(options);
        var entity = context.Model.FindEntityType(typeof(WorkoutTemplate));
        Assert.That(entity, Is.Not.Null);

        var property = entity!.FindProperty(nameof(WorkoutTemplate.Revision));
        Assert.That(property, Is.Not.Null);
        Assert.That(property!.IsConcurrencyToken, Is.True);
        Assert.That(property.IsNullable, Is.False);
    }
}

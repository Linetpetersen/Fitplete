using System.ComponentModel.DataAnnotations;
using Fitplete.Domain.Account;
using Fitplete.Mobile.Models;

namespace Fitplete.Tests.Account;

[TestFixture]
public sealed class ProfileMeasurementTests
{
    private static IEnumerable<decimal?> ValidMeasurements => new decimal?[] { null, 0.01m, 57m, 175.25m, 175.2500m, 9999.99m };
    private static IEnumerable<decimal> InvalidMeasurements => new[] { -1m, 0m, 0.001m, 175.125m, 9999.999m, 10000m, decimal.MaxValue };

    [TestCaseSource(nameof(ValidMeasurements))]
    public void OptionalAndRepresentableMeasurements_AreAcceptedByDomainAndBothForms(decimal? value)
    {
        var user = NewUser(value, value);
        Assert.That(user.HeightCm, Is.EqualTo(value));
        Assert.That(user.WeightKg, Is.EqualTo(value));
        Assert.That(Validate(new RegisterRequest { HeightCm = value, WeightKg = value }), Is.Empty);
        Assert.That(Validate(new UpdateProfileRequest { HeightCm = value, WeightKg = value }), Is.Empty);
    }

    [TestCaseSource(nameof(InvalidMeasurements))]
    public void InvalidMeasurements_AreRejectedByDomainAndBothForms(decimal value)
    {
        Assert.Throws<ArgumentException>(() => NewUser(value, null));
        Assert.Throws<ArgumentException>(() => NewUser(null, value));
        Assert.That(Validate(new RegisterRequest { HeightCm = value, WeightKg = value }), Has.Count.EqualTo(2));
        Assert.That(Validate(new UpdateProfileRequest { HeightCm = value, WeightKg = value }), Has.Count.EqualTo(2));
    }

    [Test]
    public void InvalidProfileUpdate_DoesNotPartiallyChangeUser()
    {
        var user = NewUser(175m, 65m);
        Assert.Throws<ArgumentException>(() => user.UpdateDetails("ChangedName", "changed@example.com",
            user.BirthDate, null, 10000m, 65m));
        Assert.That(user.UserName, Is.EqualTo("ProfileTest"));
        Assert.That(user.Email, Is.EqualTo("profile@example.com"));
        Assert.That(user.HeightCm, Is.EqualTo(175m));
    }

    private static List<ValidationResult> Validate(object model)
    {
        var errors = new List<ValidationResult>();
        foreach (string field in new[] { "HeightCm", "WeightKg" })
            Validator.TryValidateProperty(model.GetType().GetProperty(field)!.GetValue(model),
                new ValidationContext(model) { MemberName = field }, errors);
        return errors;
    }

    private static User NewUser(decimal? height, decimal? weight) =>
        new("ProfileTest", "profile@example.com", "hash", new(2000, 1, 1), null, height, weight);
}

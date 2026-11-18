using System.Globalization;
using Fitplete.Mobile.Models;

namespace Fitplete.Tests.Mobile;

[TestFixture]
public sealed class WorkoutTargetInputTests
{
    [TestCase("")]
    [TestCase("0")]
    [TestCase("-1")]
    [TestCase("1.5")]
    [TestCase("1001")]
    public void InvalidRepetitions_CannotReusePreviousValidValue(string text)
    {
        var set = new WorkoutTemplateSetForm { TargetRepetitions = 8, RepetitionsText = text };
        Assert.That(set.IsValid, Is.False);
    }

    [TestCase("-1")]
    [TestCase("2000.01")]
    [TestCase("62.125")]
    [TestCase("wrong")]
    public void InvalidWeight_IsNotSilentlySavedAsBlankOrRounded(string text)
    {
        var set = new WorkoutTemplateSetForm { WeightText = text };
        Assert.That(set.IsValid, Is.False);
    }

    [TestCase("da-DK")]
    [TestCase("ar-SA")]
    public void NativeNumberInput_IsInvariantAndSupportsOptionalWeight(string culture)
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            var set = new WorkoutTemplateSetForm { TargetRepetitions = 8, TargetWeightKg = 62.25m };
            Assert.That(set.WeightText, Is.EqualTo("62.25"));
            Assert.That(set.IsValid, Is.True);
            Assert.That(set.TargetWeightKg, Is.EqualTo(62.25m));
            set.WeightText = string.Empty;
            Assert.That(set.IsValid, Is.True);
            Assert.That(set.TargetWeightKg, Is.Null);
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }
}

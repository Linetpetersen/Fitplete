using System.Globalization;
using Fitplete.Mobile.Models;

namespace Fitplete.Tests.Mobile;

[TestFixture]
public sealed class ActiveSetInputTests
{
    [Test]
    public void EmptyDraftIsValidButCompletedSetNeedsRepetitions()
    {
        var set = new WorkoutSessionSetForm();
        Assert.That(set.IsValid, Is.True);
        set.IsCompleted = true;
        Assert.That(set.IsValid, Is.False);
    }

    [TestCase("0")]
    [TestCase("-1")]
    [TestCase("1001")]
    [TestCase("1.5")]
    public void InvalidRepetitionsAreNotSilentlyConvertedToUnknown(string text)
    {
        var set = new WorkoutSessionSetForm { Repetitions = 8, RepetitionsText = text };
        Assert.That(set.IsValid, Is.False);
    }

    [TestCase("-1")]
    [TestCase("2000.01")]
    [TestCase("62.125")]
    [TestCase("wrong")]
    public void InvalidWeightCannotReusePriorValueOrBeRounded(string text)
    {
        var set = new WorkoutSessionSetForm { WeightKg = 60, WeightText = text };
        Assert.That(set.IsValid, Is.False);
    }

    [Test]
    public void DecimalInputIsInvariantAndClearingOptionalValuesReallyClearsThem()
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("da-DK");
            var set = new WorkoutSessionSetForm { Repetitions = 8, WeightKg = 62.25m, IsCompleted = true };
            Assert.That(set.IsValid, Is.True);
            Assert.That(set.WeightText, Is.EqualTo("62.25"));
            set.WeightText = "";
            Assert.That(set.WeightKg, Is.Null);
            Assert.That(set.IsValid, Is.True);
            set.RepetitionsText = "";
            Assert.That(set.Repetitions, Is.Null);
            Assert.That(set.IsValid, Is.False);
        }
        finally { CultureInfo.CurrentCulture = before; }
    }
}

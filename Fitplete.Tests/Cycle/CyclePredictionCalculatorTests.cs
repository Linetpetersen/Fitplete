using Fitplete.Application.Cycle;
using Fitplete.Domain.Cycle;

namespace Fitplete.Tests.Cycle;

[TestFixture]
public sealed class CyclePredictionCalculatorTests
{
    private static CycleProfile Profile(bool automatic)
    {
        var profile = new CycleProfile(Guid.NewGuid()); profile.ConfigurePrediction(28, 4, automatic); return profile;
    }

    [Test]
    public void ManualValues_AreRetainedUntilUserChoosesAutomatic()
    {
        var profile = Profile(false);
        var result = CyclePredictionCalculator.Calculate(profile, new([30, 29, 31], [5, 5, 6]));
        Assert.That(result.CanUseAutomaticPrediction, Is.True);
        Assert.That(result.IsAutomaticPredictionActive, Is.False);
        Assert.That(result.EffectiveCycleLength, Is.EqualTo(28));
        Assert.That(result.SuggestedCycleLength, Is.EqualTo(30));
        Assert.That(profile.TypicalPeriodLength, Is.EqualTo(4));
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    public void TooFewCompletedCycles_FallsBackToManualWithoutForgettingPreference(int count)
    {
        var profile = Profile(true);
        var result = CyclePredictionCalculator.Calculate(profile, new(Enumerable.Repeat(30, count).ToArray(), [5, 5, 5, 5]));
        Assert.That(result.UseAutomaticPrediction, Is.True);
        Assert.That(result.CanUseAutomaticPrediction, Is.False);
        Assert.That(result.IsAutomaticPredictionActive, Is.False);
        Assert.That(result.EffectiveCycleLength, Is.EqualTo(28));
        Assert.That(result.EffectivePeriodLength, Is.EqualTo(4));
    }

    [Test]
    public void Automatic_UsesRoundedMedianOfOnlySixMostRecentSamples()
    {
        var result = CyclePredictionCalculator.Calculate(Profile(true), new([27, 28, 29, 30, 31, 90, 300], [3, 4, 5, 6, 7, 30, 30]));
        Assert.That(result.IsAutomaticPredictionActive, Is.True);
        Assert.That(result.CycleSampleCount, Is.EqualTo(6));
        Assert.That(result.PeriodSampleCount, Is.EqualTo(6));
        Assert.That(result.EffectiveCycleLength, Is.EqualTo(30));
        Assert.That(result.EffectivePeriodLength, Is.EqualTo(6));
    }

    [Test]
    public void InvalidHistoricalPair_FallsBackWithoutClampingOrInventingLengths()
    {
        var result = CyclePredictionCalculator.Calculate(Profile(true), new([28, 29, 30], [40, 45, 50]));
        Assert.That(result.SuggestedPeriodLength, Is.EqualTo(45));
        Assert.That(result.CanUseAutomaticPrediction, Is.False);
        Assert.That(result.EffectivePeriodLength, Is.EqualTo(4));
    }

    [Test]
    public void BothManualLengthsAreRequired_EvenWithHistoricalSamples()
    {
        var profile = new CycleProfile(Guid.NewGuid()); profile.SetPeriodLength(5);
        var result = CyclePredictionCalculator.Calculate(profile, new([28, 29, 30], [5, 5, 5]));
        Assert.That(result.HasRequiredSettings, Is.False);
        Assert.That(result.EffectiveCycleLength, Is.Null);
        Assert.That(result.EffectivePeriodLength, Is.Null);
    }

    [TestCase(null, 5)]
    [TestCase(28, null)]
    [TestCase(5, 5)]
    [TestCase(366, 5)]
    [TestCase(28, 31)]
    public void InvalidSettings_DoNotPartiallyUpdateProfile(int? cycle, int? period)
    {
        var profile = Profile(false);
        Assert.Throws<ArgumentException>(() => profile.ConfigurePrediction(cycle, period, true));
        Assert.That(profile.TypicalCycleLength, Is.EqualTo(28));
        Assert.That(profile.TypicalPeriodLength, Is.EqualTo(4));
        Assert.That(profile.UseAutomaticPrediction, Is.False);
    }
}

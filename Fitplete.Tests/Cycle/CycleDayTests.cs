using Fitplete.Domain.Cycle;

namespace Fitplete.Tests.Cycle;

[TestFixture]
public sealed class CycleDayTests
{
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly DateOnly Date = new(2026, 11, 20);

    [Test]
    public void LegacyMood_IsRetained()
    {
        var day = new CycleDay(Owner, Date, CycleSymptom.Cramps, CycleMood.Happy);
        Assert.That(day.Moods, Is.EqualTo(new[] { CycleMood.Happy }));
        Assert.That(day.MoodMask, Is.EqualTo(2));
    }

    [Test]
    public void MultipleMoodsBleedingAndNote_RoundTripAndReplace()
    {
        var day = new CycleDay(Owner, Date, CycleSymptom.Cramps | CycleSymptom.Headache, null,
            [CycleMood.Happy, CycleMood.Energetic],
            CycleBleeding.Medium, "  Æble, ømhed og gåtur\nAnden linje  ");
        Assert.That(day.Moods, Is.EqualTo(new[] { CycleMood.Happy, CycleMood.Energetic }));
        Assert.That(day.Note, Is.EqualTo("Æble, ømhed og gåtur\nAnden linje"));
        day.Update(CycleSymptom.None, null, []);
        Assert.That(day.HasEntries, Is.False);
        Assert.That(day.Moods, Is.Empty);
    }

    [TestCase(0)]
    [TestCase(5)]
    public void InvalidBleeding_IsRejected(int bleeding) => Assert.Throws<ArgumentException>(() =>
        new CycleDay(Owner, Date, CycleSymptom.None, null, bleeding: (CycleBleeding)bleeding));

    [Test]
    public void InvalidMoodsAndOverlongNotes_AreRejected()
    {
        Assert.Throws<ArgumentException>(() => new CycleDay(Owner, Date, 0, null, [(CycleMood)0]));
        Assert.Throws<ArgumentException>(() => new CycleDay(Owner, Date, 0, null, [(CycleMood)13]));
        Assert.Throws<ArgumentException>(() => new CycleDay(Owner, Date, 0, null, note: new string('x', 1001)));
        Assert.That(new CycleDay(Owner, Date, 0, null, note: new string('x', 1000)).Note, Has.Length.EqualTo(1000));
    }

    [Test]
    public void NoteOrBleedingAlone_IsAnEntry_ButWhitespaceIsNot()
    {
        Assert.That(new CycleDay(Owner, Date, 0, null, note: "Gåtur").HasEntries, Is.True);
        Assert.That(new CycleDay(Owner, Date, 0, null, bleeding: CycleBleeding.Spotting).HasEntries, Is.True);
        Assert.That(new CycleDay(Owner, Date, 0, null, note: " \r\n ").HasEntries, Is.False);
    }
}

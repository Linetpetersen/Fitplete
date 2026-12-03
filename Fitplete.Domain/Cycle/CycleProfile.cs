namespace Fitplete.Domain.Cycle;

public sealed class CycleProfile
{
    public Guid UserId { get; private set; }
    public int? TypicalCycleLength { get; private set; }
    public int? TypicalPeriodLength { get; private set; }
    public bool UseAutomaticPrediction { get; private set; }
    public int Revision { get; private set; } = 1;

    private CycleProfile() { }

    public CycleProfile(Guid userId)
    {
        if (userId == Guid.Empty) throw new ArgumentException("A valid user is required.", nameof(userId));
        UserId = userId;
    }

    public void SetCycleLength(int? days)
    {
        if (days is < 1 or > 365)
            throw new ArgumentException("Angiv en cykluslængde mellem 1 og 365 dage.", nameof(days));
        TypicalCycleLength = days;
    }

    public void AdvanceRevision() => Revision = checked(Revision + 1);

    public void ConfigurePrediction(int? cycleLength, int? periodLength, bool useAutomaticPrediction)
    {
        if (cycleLength is null) throw new ArgumentException("Angiv cykluslængden i dage.");
        if (periodLength is null) throw new ArgumentException("Angiv menstruationslængden i dage.");
        if (cycleLength is < 1 or > 365) throw new ArgumentException("Angiv en cykluslængde mellem 1 og 365 dage.");
        if (periodLength is < 1 or > 30) throw new ArgumentException("Angiv mellem 1 og 30 menstruationsdage.");
        if (cycleLength <= periodLength) throw new ArgumentException("Cykluslængden skal være længere end menstruationslængden.");
        TypicalCycleLength = cycleLength;
        TypicalPeriodLength = periodLength;
        UseAutomaticPrediction = useAutomaticPrediction;
    }

    public void SetPeriodLength(int? days)
    {
        if (days is < 1 or > 30)
            throw new ArgumentException("Angiv en menstruationslængde mellem 1 og 30 dage.", nameof(days));
        TypicalPeriodLength = days;
    }

    public DateOnly? PredictNextStart(DateOnly? latestStart)
    {
        if (!TypicalCycleLength.HasValue || !latestStart.HasValue) return null;
        if (latestStart.Value.DayNumber > DateOnly.MaxValue.DayNumber - TypicalCycleLength.Value) return null;
        return latestStart.Value.AddDays(TypicalCycleLength.Value);
    }
}

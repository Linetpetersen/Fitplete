namespace Fitplete.Domain.Cycle;

public sealed class MenstrualPeriod
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public DateOnly? ExpectedEndDate { get; private set; }

    private MenstrualPeriod() { }

    public MenstrualPeriod(Guid userId, DateOnly startDate, DateOnly? endDate)
    {
        if (userId == Guid.Empty) throw new ArgumentException("A valid user is required.", nameof(userId));
        Id = Guid.NewGuid();
        UserId = userId;
        Update(startDate, endDate);
    }

    public void Update(DateOnly startDate, DateOnly? endDate)
    {
        if (startDate == default) throw new ArgumentException("Angiv en startdato.");
        if (endDate.HasValue && (endDate.Value == default || endDate.Value < startDate))
            throw new ArgumentException("Slutdatoen skal være på eller efter startdatoen.");
        DateOnly? expected = ExpectedEndDate.HasValue
            ? LastDay(startDate, ExpectedEndDate.Value.DayNumber - StartDate.DayNumber + 1) : null;
        StartDate = startDate;
        EndDate = endDate;
        ExpectedEndDate = expected;
    }

    public void SetExpectedDuration(int days) => ExpectedEndDate = LastDay(StartDate, days);

    public DateOnly EffectiveEnd(DateOnly today) => EndDate ?? ExpectedEndDate ?? today;

    public DateOnly? CompletedEnd(DateOnly today) => EndDate ?? (ExpectedEndDate < today ? ExpectedEndDate : null);
    public bool IsAutomaticallyEnded(DateOnly today) => EndDate is null && ExpectedEndDate < today;

    private static DateOnly LastDay(DateOnly start, int days)
    {
        if (days is < 1 or > 30 || start.DayNumber > DateOnly.MaxValue.DayNumber - days + 1)
            throw new ArgumentException("Menstruationslængden skal være 1–30 dage og give en gyldig slutdato.");
        return start.AddDays(days - 1);
    }
}

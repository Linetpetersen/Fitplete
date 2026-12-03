using Fitplete.Application.Cycle;
using Fitplete.Domain.Cycle;

namespace Fitplete.Tests.Cycle;

[TestFixture]
public sealed class CycleServiceTests
{
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly DateOnly Today = new(2026, 11, 20);
    private static CycleService Service(MemoryRepository repository) => new(repository, new Clock());

    [TestCase(3)]
    [TestCase(5)]
    [TestCase(7)]
    public async Task Stop_UsesFirstNonBleedingDay_AndCanShortenOrExtendProjectedRange(int offset)
    {
        var repo = new MemoryRepository(); var service = new CycleService(repo, new Clock(offset));
        await service.SaveSettingsAsync(Owner, new(365, 0, 5));
        var started = await service.StartPeriodAsync(Owner, new(Today, 1));
        var selected = await service.GetOverviewAsync(Owner, Today.AddDays(offset));
        if (offset < 5) Assert.That(selected.StoppablePeriod!.Id, Is.EqualTo(started.PeriodId));
        else Assert.That(selected.StoppablePeriod, Is.Null, "After the default last day the period is automatically finished");
        await service.StopPeriodAsync(Owner, started.PeriodId!.Value, new(Today.AddDays(offset), 2));
        var calendar = await CalendarEventsAsync(service, Owner, Today, Today.AddDays(10));
        Assert.That(calendar, Has.Count.EqualTo(offset));
        Assert.That(calendar.Select(d => d.Date), Is.EqualTo(Enumerable.Range(0, offset).Select(Today.AddDays)));
        Assert.That(calendar.All(d => !d.IsEstimate && !d.IsProjectedPeriod), Is.True);
        Assert.That((await service.GetOverviewAsync(Owner, Today.AddDays(offset))).Period, Is.Null);
        Assert.That((await service.GetOverviewAsync(Owner, Today.AddDays(offset))).StoppablePeriod, Is.Null);
        Assert.That(repo.Periods.Single().EndDate, Is.EqualTo(Today.AddDays(offset - 1)));
    }

    [Test]
    public async Task Stop_RejectsInvalidDatesStaleRevisionAndForeignOwner()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SaveSettingsAsync(Owner, new(365, 0, 5));
        var started = await service.StartPeriodAsync(Owner, new(Today.AddDays(-2), 1));
        var id = started.PeriodId!.Value;
        await Assert.ThrowsAsync<ArgumentException>(() => service.StopPeriodAsync(Owner, id, new(Today.AddDays(-2), 2)));
        await Assert.ThrowsAsync<ArgumentException>(() => service.StopPeriodAsync(Owner, id, new(Today.AddDays(1), 2)));
        await Assert.ThrowsAsync<CycleConflictException>(() => service.StopPeriodAsync(Owner, id, new(Today, 1)));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.StopPeriodAsync(Guid.NewGuid(), id, new(Today, 0)));
        Assert.That(repo.Profiles[Owner].Revision, Is.EqualTo(2));
        Assert.That(repo.Periods.Single().EndDate, Is.Null);
    }

    [Test]
    public async Task Start_CanExplicitlyReplaceEarlierClosedRegistrationWithChosenStartAndNormalDuration()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SaveSettingsAsync(Owner, new(365, 0, 5));
        var old = await service.SavePeriodAsync(Owner, null, new(Today.AddDays(-1), Today, 1));
        var restarted = await service.StartPeriodAsync(Owner, new(Today, 2, old.PeriodId));
        Assert.That(restarted.PeriodId, Is.EqualTo(old.PeriodId));
        Assert.That(repo.Periods, Has.Count.EqualTo(1));
        Assert.That(repo.Periods.Single().StartDate, Is.EqualTo(Today));
        Assert.That(repo.Periods.Single().EndDate, Is.Null);
        Assert.That(repo.Periods.Single().ExpectedEndDate, Is.EqualTo(Today.AddDays(4)));
        Assert.That((await CalendarEventsAsync(service, Owner, Today, Today.AddDays(10))).Count, Is.EqualTo(5));
    }

    [Test]
    public async Task LatestClosedPeriod_DoesNotOfferStopForAnOlderOpenPeriod()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SaveSettingsAsync(Owner, new(365, 0, 2));
        await service.StartPeriodAsync(Owner, new(Today.AddDays(-10), 1));
        await service.SavePeriodAsync(Owner, null, new(Today.AddDays(-5), Today.AddDays(-4), 2));
        Assert.That((await service.GetOverviewAsync(Owner, Today)).StoppablePeriod, Is.Null);
    }

    [Test]
    public async Task Start_OnChosenDay_CanCorrectAnExistingOpenStartWithoutAddingOverlappingRows()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SaveSettingsAsync(Owner, new(365, 0, 5));
        var old = await service.StartPeriodAsync(Owner, new(Today.AddDays(-1), 1));
        await service.StartPeriodAsync(Owner, new(Today, 2, old.PeriodId));
        Assert.That(repo.Periods.Single().StartDate, Is.EqualTo(Today));
        Assert.That(repo.Periods.Single().ExpectedEndDate, Is.EqualTo(Today.AddDays(4)));
        Assert.That((await CalendarEventsAsync(service, Owner, Today.AddDays(-1), Today.AddDays(5))).Select(d => d.Date),
            Is.EqualTo(Enumerable.Range(0, 5).Select(Today.AddDays)));
    }

    [TestCase(1)]
    [TestCase(5)]
    [TestCase(30)]
    public async Task Start_FillsConfiguredNumberOfDaysIncludingStart_AndAllowsFutureProjection(int length)
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SaveSettingsAsync(Owner, new(365, 0, length));
        var started = await service.StartPeriodAsync(Owner, new(Today, 1));
        var period = (await service.GetPeriodAsync(Owner, started.PeriodId!.Value)).Period;
        Assert.That(period.EndDate, Is.Null);
        Assert.That(period.ExpectedEndDate, Is.EqualTo(Today.AddDays(length - 1)));
        var calendar = await CalendarEventsAsync(service, Owner, Today.AddDays(-1), Today.AddDays(31));
        Assert.That(calendar, Has.Count.EqualTo(length));
        Assert.That(calendar.All(d => d.Menstruation && !d.IsEstimate), Is.True);
        Assert.That(calendar.Count(d => d.IsProjectedPeriod), Is.EqualTo(length - 1));
        Assert.That((await service.GetOverviewAsync(Owner, Today.AddDays(length - 1))).Period!.Id, Is.EqualTo(period.Id));
        Assert.That((await service.GetOverviewAsync(Owner, Today.AddDays(length))).Period, Is.Null);
        Assert.That(repo.Periods, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Start_RequiresConfiguredLength_AndRejectsDuplicateOrStaleStarts()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await Assert.ThrowsAsync<ArgumentException>(() => service.StartPeriodAsync(Owner, new(Today, 0)));
        Assert.That(repo.Profiles, Is.Empty);
        await service.SaveSettingsAsync(Owner, new(365, 0, 5));
        await service.StartPeriodAsync(Owner, new(Today, 1));
        await Assert.ThrowsAsync<ArgumentException>(() => service.StartPeriodAsync(Owner, new(Today, 2)));
        await Assert.ThrowsAsync<CycleConflictException>(() => service.StartPeriodAsync(Owner, new(Today, 1)));
        Assert.That(repo.Periods, Has.Count.EqualTo(1));
    }

    [TestCase(0)]
    [TestCase(31)]
    public async Task InvalidPeriodLength_DoesNotChangeExistingSettings(int length)
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SaveSettingsAsync(Owner, new(28, 0, 5));
        await Assert.ThrowsAsync<ArgumentException>(() => service.SaveSettingsAsync(Owner, new(30, 1, length)));
        Assert.That(repo.Profiles[Owner].TypicalCycleLength, Is.EqualTo(28));
        Assert.That(repo.Profiles[Owner].TypicalPeriodLength, Is.EqualTo(5));
        Assert.That(repo.Profiles[Owner].Revision, Is.EqualTo(1));
    }

    [Test]
    public async Task LengthChange_DoesNotRewriteExistingExpectedDuration_AndNewStartUsesNewLength()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SaveSettingsAsync(Owner, new(365, 0, 5));
        var first = await service.StartPeriodAsync(Owner, new(Today.AddDays(-10), 1));
        await service.SaveSettingsAsync(Owner, new(365, 2, 7));
        var second = await service.StartPeriodAsync(Owner, new(Today, 3));
        Assert.That((await service.GetPeriodAsync(Owner, first.PeriodId!.Value)).Period.ExpectedEndDate, Is.EqualTo(Today.AddDays(-6)));
        Assert.That((await service.GetPeriodAsync(Owner, second.PeriodId!.Value)).Period.ExpectedEndDate, Is.EqualTo(Today.AddDays(6)));
    }

    [TestCase(2)]
    [TestCase(8)]
    public async Task ActualEnd_CanShortenOrExtendExpectedCalendarRange(int endOffset)
    {
        var repo = new MemoryRepository(); var service = Service(repo); var start = Today.AddDays(-10);
        await service.SaveSettingsAsync(Owner, new(365, 0, 5));
        var period = await service.StartPeriodAsync(Owner, new(start, 1));
        await service.SavePeriodAsync(Owner, period.PeriodId, new(start, start.AddDays(endOffset), 2));
        var days = await CalendarEventsAsync(service, Owner, start, Today.AddDays(10));
        Assert.That(days, Has.Count.EqualTo(endOffset + 1));
        Assert.That(days.All(d => d.Menstruation && !d.IsProjectedPeriod), Is.True);
    }

    [Test]
    public async Task SettingLength_InitializesLegacyOpenPeriodWithoutChangingActualEnd()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        var legacy = await service.SavePeriodAsync(Owner, null, new(Today.AddDays(-1), null, 0));
        await service.SaveSettingsAsync(Owner, new(365, 1, 5));
        var period = (await service.GetPeriodAsync(Owner, legacy.PeriodId!.Value)).Period;
        Assert.That(period.ExpectedEndDate, Is.EqualTo(Today.AddDays(3)));
        Assert.That(period.EndDate, Is.Null);
        Assert.That((await CalendarEventsAsync(service, Owner, Today.AddDays(-1), Today.AddDays(10))), Has.Count.EqualTo(5));
    }

    [Test]
    public void ExpectedEnd_HandlesMonthBoundariesAndMovesWithEditedStart()
    {
        var period = new MenstrualPeriod(Owner, new(2028, 2, 27), null);
        period.SetExpectedDuration(5);
        Assert.That(period.ExpectedEndDate, Is.EqualTo(new DateOnly(2028, 3, 2)));
        period.Update(new(2028, 2, 28), null);
        Assert.That(period.ExpectedEndDate, Is.EqualTo(new DateOnly(2028, 3, 3)));
    }

    [Test]
    public async Task ExpandedEvents_PreserveNewFlagsAndMoodAlongsideOldValues()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SaveDayAsync(Owner, Today, new(CycleSymptom.Cramps | CycleSymptom.SleepProblems | CycleSymptom.Dizziness, CycleMood.Stressed, 0));
        var overview = await service.GetOverviewAsync(Owner, Today);
        Assert.That(overview.Symptoms, Is.EqualTo(CycleSymptom.Cramps | CycleSymptom.SleepProblems | CycleSymptom.Dizziness));
        Assert.That(overview.Mood, Is.EqualTo(CycleMood.Stressed));
        Assert.That((int)CycleSymptom.BackPain, Is.EqualTo(32));
        Assert.That((int)CycleMood.Anxious, Is.EqualTo(5));
    }

    [Test]
    public async Task NewUser_HasNoPredictionAndReadingCreatesNoRows()
    {
        var repo = new MemoryRepository();
        var overview = await Service(repo).GetOverviewAsync(Owner, Today);
        Assert.That(overview.Revision, Is.Zero);
        Assert.That(overview.TypicalCycleLength, Is.Null);
        Assert.That(overview.NextPeriodDate, Is.Null);
        Assert.That(repo.Profiles, Is.Empty);
        Assert.That(repo.Saves, Is.Zero);
    }

    [Test]
    public async Task Forecasts_AppearOnlyInCalendar_AndNeverCreatePeriodRecords()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SaveSettingsAsync(Owner, new(28, 0, 5));
        Assert.That((await service.GetOverviewAsync(Owner, Today)).NextPeriodDate, Is.Null);
        var first = await service.SavePeriodAsync(Owner, null, new(new(2026, 10, 10), new(2026, 10, 14), 1));
        var second = await service.SavePeriodAsync(Owner, null, new(new(2026, 11, 10), null, first.Revision));
        var overview = await service.GetOverviewAsync(Owner, Today);
        Assert.That(overview.NextPeriodDate, Is.Null);
        Assert.That(overview.StoppablePeriod, Is.Null);
        Assert.That((await service.GetPeriodAsync(Owner, second.PeriodId!.Value)).Period.IsAutomaticallyEnded, Is.True);
        var calendar = await CalendarEventsAsync(service, Owner, new(2026, 12, 1), new(2026, 12, 31));
        Assert.That(calendar.Select(d => d.Date), Is.EqualTo(Enumerable.Range(8, 5).Select(day => new DateOnly(2026, 12, day))));
        Assert.That(calendar.All(d => d.IsEstimate), Is.True);
        Assert.That(repo.Periods, Has.Count.EqualTo(2));
        Assert.That(repo.Days, Is.Empty);
        Assert.That(repo.Saves, Is.EqualTo(3));
        await service.DeletePeriodAsync(Owner, second.PeriodId!.Value, second.Revision);
        Assert.That((await service.GetOverviewAsync(Owner, Today)).NextPeriodDate, Is.Null);
    }

    [Test]
    public void Prediction_UsesCalendarDaysAcrossLeapYearsAndCanBeDisabled()
    {
        var profile = new CycleProfile(Owner);
        profile.SetCycleLength(2);
        Assert.That(profile.PredictNextStart(new(2028, 2, 28)), Is.EqualTo(new DateOnly(2028, 3, 1)));
        Assert.That(profile.PredictNextStart(DateOnly.MaxValue), Is.Null);
        profile.SetCycleLength(null);
        Assert.That(profile.PredictNextStart(new(2028, 2, 28)), Is.Null);
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(366)]
    public async Task InvalidLength_DoesNotCreateProfile(int length)
    {
        var repo = new MemoryRepository();
        await Assert.ThrowsAsync<ArgumentException>(() => Service(repo).SaveSettingsAsync(Owner, new(length, 0, 5)));
        Assert.That(repo.Profiles, Is.Empty);
        Assert.That(repo.Saves, Is.Zero);
    }

    [Test]
    public void Period_InvalidUpdate_PreservesOriginalDates()
    {
        var period = new MenstrualPeriod(Owner, Today.AddDays(-5), null);
        Assert.Throws<ArgumentException>(() => period.Update(Today, Today.AddDays(-1)));
        Assert.That(period.StartDate, Is.EqualTo(Today.AddDays(-5)));
        Assert.That(period.EndDate, Is.Null);
    }

    [TestCase(11, 13)]
    [TestCase(10, 10)]
    [TestCase(14, 16)]
    [TestCase(9, 15)]
    public async Task OverlappingPeriods_AreRejectedInclusively(int first, int last)
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SavePeriodAsync(Owner, null, new(new(2026, 11, 10), new(2026, 11, 14), 0));
        await Assert.ThrowsAsync<ArgumentException>(() => service.SavePeriodAsync(Owner, null,
            new(new(2026, 11, first), new(2026, 11, last), 1)));
        Assert.That(repo.Periods, Has.Count.EqualTo(1));
        Assert.That(repo.Profiles[Owner].Revision, Is.EqualTo(1));
    }

    [Test]
    public async Task OpenPeriod_BlocksLaterPeriodUntilEndIsRecorded_AndCanBeEdited()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        var open = await service.SavePeriodAsync(Owner, null, new(Today.AddDays(-10), null, 0));
        await Assert.ThrowsAsync<ArgumentException>(() => service.SavePeriodAsync(Owner, null, new(Today, null, 1)));
        await service.SavePeriodAsync(Owner, open.PeriodId, new(Today.AddDays(-10), Today.AddDays(-5), 1));
        await service.SavePeriodAsync(Owner, null, new(Today, null, 2));
        Assert.That(repo.Periods, Has.Count.EqualTo(2));
        Assert.That(repo.Profiles[Owner].Revision, Is.EqualTo(3));
    }

    [Test]
    public async Task FutureMenstruationDatesAndMissingEventDates_AreRejectedBeforeSaving()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await Assert.ThrowsAsync<ArgumentException>(() => service.SavePeriodAsync(Owner, null, new(Today.AddDays(1), null, 0)));
        await Assert.ThrowsAsync<ArgumentException>(() => service.SavePeriodAsync(Owner, null, new(Today, Today.AddDays(1), 0)));
        await Assert.ThrowsAsync<ArgumentException>(() => service.SavePeriodAsync(Owner, null, new(default, null, 0)));
        await Assert.ThrowsAsync<ArgumentException>(() => service.SaveDayAsync(Owner, default, new(CycleSymptom.Cramps, null, 0)));
        Assert.That(repo.Saves, Is.Zero);
        Assert.That(repo.Profiles, Is.Empty);
    }

    [TestCase(-1, null)]
    [TestCase(16384, null)]
    [TestCase(0, 0)]
    [TestCase(0, 13)]
    public async Task InvalidSymptomOrMood_IsRejected(int symptoms, int? mood)
    {
        var repo = new MemoryRepository();
        await Assert.ThrowsAsync<ArgumentException>(() => Service(repo).SaveDayAsync(Owner, Today,
            new((CycleSymptom)symptoms, (CycleMood?)mood, 0)));
        Assert.That(repo.Saves, Is.Zero);
    }

    [Test]
    public async Task Day_CanBeUpdatedAndClearedWithoutRemovingMenstruation()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SavePeriodAsync(Owner, null, new(Today, null, 0));
        await service.SaveDayAsync(Owner, Today, new(CycleSymptom.Cramps | CycleSymptom.Headache, CycleMood.Sad, 1));
        await service.SaveDayAsync(Owner, Today, new(CycleSymptom.None, CycleMood.Happy, 2));
        var overview = await service.GetOverviewAsync(Owner, Today);
        Assert.That(overview.Symptoms, Is.EqualTo(CycleSymptom.None));
        Assert.That(overview.Mood, Is.EqualTo(CycleMood.Happy));
        Assert.That(repo.Days, Has.Count.EqualTo(1));
        await service.SaveDayAsync(Owner, Today, new(CycleSymptom.None, null, 3));
        Assert.That(repo.Days, Is.Empty);
        Assert.That(repo.Periods, Has.Count.EqualTo(1));
        Assert.That(repo.Profiles[Owner].Revision, Is.EqualTo(4));
    }

    [Test]
    public async Task Calendar_CombinesDayWithPeriod_AndNeverExtendsActualBleedingIntoFuture()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SavePeriodAsync(Owner, null, new(Today.AddDays(-2), null, 0));
        await service.SaveDayAsync(Owner, Today, new(CycleSymptom.Cramps, CycleMood.Neutral, 1));
        var days = await CalendarEventsAsync(service, Owner, Today.AddDays(-2), Today.AddDays(4));
        Assert.That(days, Has.Count.EqualTo(3));
        Assert.That(days.All(d => d.Menstruation && !d.IsEstimate && d.Date <= Today), Is.True);
        Assert.That(days.Single(d => d.Date == Today).Symptoms, Is.EqualTo(CycleSymptom.Cramps));
        Assert.That(days.Single(d => d.Date == Today).Mood, Is.EqualTo(CycleMood.Neutral));
    }

    [Test]
    public async Task ForeignUser_CannotReadEditDeleteOrSeeAnotherUsersRecords()
    {
        var repo = new MemoryRepository(); var service = Service(repo); Guid other = Guid.NewGuid();
        var saved = await service.SavePeriodAsync(Owner, null, new(Today, null, 0));
        await service.SaveDayAsync(Owner, Today, new(CycleSymptom.Cramps, CycleMood.Sad, 1));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.GetPeriodAsync(other, saved.PeriodId!.Value));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.SavePeriodAsync(other, saved.PeriodId, new(Today, Today, 0)));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.DeletePeriodAsync(other, saved.PeriodId!.Value, 0));
        Assert.That((await service.GetPeriodsAsync(other, 1)).Items, Is.Empty);
        Assert.That(await CalendarEventsAsync(service, other, Today.AddDays(-2), Today.AddDays(2)), Is.Empty);
        Assert.That((await service.GetOverviewAsync(other, Today)).Mood, Is.Null);
        Assert.That(repo.Profiles.ContainsKey(other), Is.False);
        Assert.That(repo.Profiles[Owner].Revision, Is.EqualTo(2));
    }

    [Test]
    public async Task SymptomsRemainVisibleWhileNextPeriodPredictionIsHidden()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SaveSettingsAsync(Owner, new(28, 0, 1));
        await service.SavePeriodAsync(Owner, null, new(Today.AddDays(-2), Today.AddDays(-2), 1));
        await service.SaveDayAsync(Owner, Today, new(CycleSymptom.Headache, CycleMood.Irritable, 2));
        var entries = await CalendarEventsAsync(service, Owner, Today, Today);
        Assert.That(entries, Has.Count.EqualTo(1));
        Assert.That(entries[0].Date, Is.EqualTo(Today));
        Assert.That(entries[0].Symptoms, Is.EqualTo(CycleSymptom.Headache));
        Assert.That(entries[0].IsEstimate, Is.False);
        Assert.That(repo.Periods, Has.Count.EqualTo(1));
        Assert.That(repo.Days, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task AllWrites_RejectStaleRevisionsWithoutMutatingData()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        var saved = await service.SavePeriodAsync(Owner, null, new(Today, null, 0));
        await service.SaveSettingsAsync(Owner, new(28, 1, 5));
        await Assert.ThrowsAsync<CycleConflictException>(() => service.SaveSettingsAsync(Owner, new(30, 1, 5)));
        await Assert.ThrowsAsync<CycleConflictException>(() => service.SavePeriodAsync(Owner, saved.PeriodId, new(Today, Today, 1)));
        await Assert.ThrowsAsync<CycleConflictException>(() => service.DeletePeriodAsync(Owner, saved.PeriodId!.Value, 1));
        await Assert.ThrowsAsync<CycleConflictException>(() => service.SaveDayAsync(Owner, Today, new(CycleSymptom.Cramps, null, 1)));
        Assert.That(repo.Profiles[Owner].Revision, Is.EqualTo(2));
        Assert.That(repo.Profiles[Owner].TypicalCycleLength, Is.EqualTo(28));
        Assert.That(repo.Periods.Single().EndDate, Is.Null);
        Assert.That(repo.Days, Is.Empty);
    }

    [TestCase(null)]
    [TestCase(-1)]
    public async Task MissingOrNegativeRevision_IsRejected(int? revision)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Service(new()).SaveSettingsAsync(Owner, new(28, revision, 5)));
    }

    [Test]
    public async Task History_IsPrivatePagedAndNewestFirst()
    {
        var repo = new MemoryRepository(); Guid other = Guid.NewGuid();
        for (int i = 0; i < 31; i++) repo.Periods.Add(new(Owner, Today.AddDays(-i), Today.AddDays(-i)));
        repo.Periods.Add(new(other, Today, Today));
        var first = await Service(repo).GetPeriodsAsync(Owner, 1);
        var second = await Service(repo).GetPeriodsAsync(Owner, 2);
        Assert.That(first.Items, Has.Count.EqualTo(25)); Assert.That(first.HasMore, Is.True);
        Assert.That(first.Items[0].StartDate, Is.EqualTo(Today));
        Assert.That(second.Items, Has.Count.EqualTo(6)); Assert.That(second.HasMore, Is.False);
        Assert.That(first.Items.Select(p => p.Id).Intersect(second.Items.Select(p => p.Id)), Is.Empty);
    }

    [Test]
    public async Task InvalidReadRangesAndPages_AreRejected()
    {
        var service = Service(new());
        await Assert.ThrowsAsync<ArgumentException>(() => service.GetPeriodsAsync(Owner, 0));
        await Assert.ThrowsAsync<ArgumentException>(() => service.GetPeriodsAsync(Owner, 1001));
        await Assert.ThrowsAsync<ArgumentException>(() => service.GetCalendarAsync(Owner, Today, Today.AddDays(-1)));
        await Assert.ThrowsAsync<ArgumentException>(() => service.GetCalendarAsync(Owner, Today, Today.AddDays(366)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetOverviewAsync(Guid.Empty, Today));
    }

    [Test]
    public async Task DailyDetails_ArePrivateAndAppearInOverviewAndCalendar_ThenCanBeCleared()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SaveDayAsync(Owner, Today, new(CycleSymptom.Cramps, null, 0,
            [CycleMood.Happy, CycleMood.Energetic], CycleBleeding.Heavy, "Min private note æøå"));
        var day = await service.GetOverviewAsync(Owner, Today);
        Assert.That(day.Moods, Is.EqualTo(new[] { CycleMood.Happy, CycleMood.Energetic }));
        Assert.That(day.Bleeding, Is.EqualTo(CycleBleeding.Heavy));
        Assert.That(day.Note, Is.EqualTo("Min private note æøå"));
        Assert.That((await service.GetOverviewAsync(Guid.NewGuid(), Today)).Note, Is.Null);
        var calendar = (await CalendarEventsAsync(service, Owner, Today, Today)).Single();
        Assert.That(calendar.HasNote, Is.True);
        Assert.That(calendar.Moods, Is.EqualTo(day.Moods));
        Assert.That(calendar.Bleeding, Is.EqualTo(day.Bleeding));
        Assert.That(calendar.Menstruation, Is.False, "A daily flow entry does not silently change period boundaries");
        await Assert.ThrowsAsync<CycleConflictException>(() => service.SaveDayAsync(Owner, Today, new(0, null, 0, Note: "Overskriv")));
        Assert.That(repo.Days.Single().Note, Is.EqualTo(day.Note));
        await service.SaveDayAsync(Owner, Today, new(0, null, 1, [], Bleeding: CycleBleeding.Light));
        Assert.That(repo.Days, Has.Count.EqualTo(1), "Flow alone must not be discarded");
        await service.SaveDayAsync(Owner, Today, new(0, null, 2, [], Note: "Kun note"));
        Assert.That((await CalendarEventsAsync(service, Owner, Today, Today)).Single().HasNote, Is.True);
        await service.SaveDayAsync(Owner, Today, new(0, null, 3, [], Note: "  "));
        Assert.That(repo.Days, Is.Empty);
    }

    [Test]
    public async Task InvalidDailyDetails_DoNotChangeDayOrRevision()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SaveDayAsync(Owner, Today, new(0, null, 0, Note: "Bevar"));
        await Assert.ThrowsAsync<ArgumentException>(() => service.SaveDayAsync(Owner, Today, new(0, null, 1, Note: new string('x', 1001))));
        await Assert.ThrowsAsync<ArgumentException>(() => service.SaveDayAsync(Owner, default, new(0, null, 1, Note: "Mangler dato")));
        Assert.That(repo.Days.Single().Note, Is.EqualTo("Bevar"));
        Assert.That(repo.Profiles[Owner].Revision, Is.EqualTo(1));
    }

    private static async Task<IReadOnlyList<CycleCalendarResponse>> CalendarEventsAsync(CycleService service, Guid userId, DateOnly from, DateOnly to) =>
        (await service.GetCalendarAsync(userId, from, to)).Where(d => d.Menstruation || d.Symptoms != CycleSymptom.None || d.Mood.HasValue || d.Bleeding.HasValue || d.HasNote).ToList();

    [Test]
    public async Task Forecast_UsesSeparateLengths_RepeatsAcrossMonths_AndDoesNotCreateRecords()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SaveSettingsAsync(Owner, new(28, 0, 5));
        await service.StartPeriodAsync(Owner, new(Today, 1));
        var calendar = await service.GetCalendarAsync(Owner, Today.AddDays(-1), Today.AddDays(65));
        Assert.That(calendar.Count(d => d.Menstruation && !d.IsEstimate), Is.EqualTo(5));
        Assert.That(calendar.Where(d => d.IsEstimate).Select(d => d.Date), Is.EqualTo(
            Enumerable.Range(28, 5).Concat(Enumerable.Range(56, 5)).Select(Today.AddDays)));
        Assert.That(calendar.Single(d => d.Date == Today).CycleDay, Is.EqualTo(1));
        Assert.That(calendar.Single(d => d.Date == Today.AddDays(5)).CycleDay, Is.EqualTo(6));
        Assert.That(calendar.Single(d => d.Date == Today.AddDays(28)).CycleDay, Is.EqualTo(1));
        Assert.That(calendar.Single(d => d.Date == Today.AddDays(28)).IsCycleDayEstimated, Is.True);
        Assert.That(calendar.Any(d => d.Date < Today), Is.False);
        Assert.That(repo.Periods, Has.Count.EqualTo(1));
        Assert.That(repo.Profiles[Owner].Revision, Is.EqualTo(2));
        Assert.That((await service.GetStatisticsAsync(Owner)).CompletedPeriodCount, Is.Zero);
    }

    [Test]
    public async Task NewActualStart_ResetsCycleDayAndReplacesOldForecast()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SaveSettingsAsync(Owner, new(28, 0, 5));
        await service.SavePeriodAsync(Owner, null, new(Today.AddDays(-30), Today.AddDays(-26), 1));
        await service.SavePeriodAsync(Owner, null, new(Today.AddDays(-3), Today.AddDays(-1), 2));
        var calendar = await service.GetCalendarAsync(Owner, Today.AddDays(-6), Today.AddDays(30));
        Assert.That(calendar.Single(d => d.Date == Today.AddDays(-4)).CycleDay, Is.EqualTo(27));
        Assert.That(calendar.Single(d => d.Date == Today.AddDays(-3)).CycleDay, Is.EqualTo(1));
        Assert.That(calendar.Single(d => d.Date == Today).CycleDay, Is.EqualTo(4));
        Assert.That(calendar.Where(d => d.IsEstimate).Select(d => d.Date), Is.EqualTo(Enumerable.Range(25, 5).Select(Today.AddDays)));
        Assert.That(calendar.Where(d => d.Date <= Today).All(d => !d.IsEstimate && !d.IsCycleDayEstimated), Is.True);
        Assert.That((await service.GetCalendarAsync(Guid.NewGuid(), Today, Today.AddDays(35))), Is.Empty);
    }

    [Test]
    public async Task Statistics_IncludesElapsedAutomaticEndsAndDoesNotCountFutureForecasts()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SaveSettingsAsync(Owner, new(28, 0, 5));
        await service.SavePeriodAsync(Owner, null, new(Today.AddDays(-90), Today.AddDays(-88), 1));
        await service.SavePeriodAsync(Owner, null, new(Today.AddDays(-62), Today.AddDays(-58), 2));
        await service.StartPeriodAsync(Owner, new(Today.AddDays(-34), 3));
        await service.SavePeriodAsync(Owner, null, new(Today.AddDays(-6), Today.AddDays(-3), 4));
        var stats = await service.GetStatisticsAsync(Owner);
        Assert.That(stats, Is.EqualTo(new CycleStatisticsResponse(4, 4.25, 3, 5, 3, 28, 28, 28)));
        Assert.That((await service.GetStatisticsAsync(Guid.NewGuid())).CompletedPeriodCount, Is.Zero);
        await service.GetCalendarAsync(Owner, Today, Today.AddDays(90));
        Assert.That(await service.GetStatisticsAsync(Owner), Is.EqualTo(stats), "Forecasts never become finished history");
        await service.DeletePeriodAsync(Owner, repo.Periods.Single(p => p.StartDate == Today.AddDays(-62)).Id, 5);
        Assert.That((await service.GetStatisticsAsync(Owner)).CompletedPeriodCount, Is.EqualTo(3));
    }

    [Test]
    public async Task CycleDays_UseStartBeforeRequestedRange_AndNeverInventPastStarts()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SaveSettingsAsync(Owner, new(28, 0, 5));
        await service.SavePeriodAsync(Owner, null, new(Today.AddDays(-40), Today.AddDays(-36), 1));
        var days = await service.GetCalendarAsync(Owner, Today.AddDays(-2), Today);
        Assert.That(days.Select(d => d.CycleDay), Is.EqualTo(new int?[] { 39, 40, 41 }));
        Assert.That(days.All(d => !d.IsEstimate), Is.True);
    }

    [Test]
    public async Task InvalidCycleLength_DoesNotChangeSettings_AndLegacyInvalidPairDoesNotForecast()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SaveSettingsAsync(Owner, new(28, 0, 5));
        await Assert.ThrowsAsync<ArgumentException>(() => service.SaveSettingsAsync(Owner, new(5, 1, 5)));
        Assert.That(repo.Profiles[Owner].TypicalCycleLength, Is.EqualTo(28));
        Assert.That(repo.Profiles[Owner].Revision, Is.EqualTo(1));
        repo.Profiles[Owner].SetCycleLength(5);
        var legacy = new MenstrualPeriod(Owner, Today, null); legacy.SetExpectedDuration(5); repo.Periods.Add(legacy);
        Assert.That((await service.GetCalendarAsync(Owner, Today, Today.AddDays(60))).Any(d => d.IsEstimate), Is.False);
    }

    [Test]
    public async Task ActualLongPeriod_WinsOverAnOverlappingForecast()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SaveSettingsAsync(Owner, new(10, 0, 5));
        await service.SavePeriodAsync(Owner, null, new(Today.AddDays(-14), Today, 1));
        var days = await service.GetCalendarAsync(Owner, Today, Today.AddDays(12));
        Assert.That(days.Single(d => d.Date == Today).IsEstimate, Is.False);
        Assert.That(days.Where(d => d.IsEstimate).First().Date, Is.EqualTo(Today.AddDays(6)));
    }

    [TestCase(null, 5)]
    [TestCase(28, null)]
    public async Task Settings_RequireBothLengthsWithoutCreatingOrMutatingData(int? cycle, int? period)
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await Assert.ThrowsAsync<ArgumentException>(() => service.SaveSettingsAsync(Owner, new(cycle, 0, period)));
        Assert.That(repo.Profiles, Is.Empty);
        Assert.That(repo.Saves, Is.Zero);
        await service.SaveSettingsAsync(Owner, new(28, 0, 5));
        await Assert.ThrowsAsync<ArgumentException>(() => service.SaveSettingsAsync(Owner, new(cycle, 1, period)));
        Assert.That(repo.Profiles[Owner].TypicalCycleLength, Is.EqualTo(28));
        Assert.That(repo.Profiles[Owner].Revision, Is.EqualTo(1));
    }

    [Test]
    public async Task AutomaticPreference_CanBeChosenBeforeEnoughHistory_AndActivatesWhenReady()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SaveSettingsAsync(Owner, new(28, 0, 5, true));
        var waiting = (await service.GetOverviewAsync(Owner, Today)).Prediction!;
        Assert.That(waiting.UseAutomaticPrediction, Is.True);
        Assert.That(waiting.IsAutomaticPredictionActive, Is.False);
        Assert.That(waiting.EffectiveCycleLength, Is.EqualTo(28));
        Assert.That(waiting.EffectivePeriodLength, Is.EqualTo(5));
        for (int index = 0; index < 4; index++)
            await service.StartPeriodAsync(Owner, new(Today.AddDays(-100 + index * 28), 1 + index));
        var ready = (await service.GetOverviewAsync(Owner, Today)).Prediction!;
        Assert.That(ready.IsAutomaticPredictionActive, Is.True);
        Assert.That(repo.Profiles[Owner].TypicalCycleLength, Is.EqualTo(28));
    }

    [Test]
    public async Task HybridPrediction_AppliesToCalendarAndNewStarts_PreservesManualValuesAndExistingSnapshots()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SaveSettingsAsync(Owner, new(28, 0, 4));
        for (int index = 0; index < 4; index++)
        {
            var start = Today.AddDays(-100 + index * 30);
            await service.SavePeriodAsync(Owner, null, new(start, start.AddDays(4), 1 + index));
        }
        var before = await service.GetOverviewAsync(Owner, Today);
        Assert.That(before.Prediction!.CanUseAutomaticPrediction, Is.True);
        Assert.That(before.Prediction.IsAutomaticPredictionActive, Is.False);
        await service.SaveSettingsAsync(Owner, new(28, 5, 4, true));
        var started = await service.StartPeriodAsync(Owner, new(Today, 6));
        var period = repo.Periods.Single(p => p.Id == started.PeriodId);
        Assert.That(period.ExpectedEndDate, Is.EqualTo(Today.AddDays(4)), "New starts use the effective historical period length");
        var state = await service.GetOverviewAsync(Owner, Today);
        Assert.That(state.Prediction!.EffectiveCycleLength, Is.EqualTo(30));
        Assert.That(state.Prediction.EffectivePeriodLength, Is.EqualTo(5));
        Assert.That(state.TypicalCycleLength, Is.EqualTo(28));
        Assert.That(state.TypicalPeriodLength, Is.EqualTo(4));
        Assert.That((await service.GetCalendarAsync(Owner, Today.AddDays(25), Today.AddDays(35))).Where(d => d.IsEstimate).Select(d => d.Date),
            Is.EqualTo(Enumerable.Range(30, 5).Select(Today.AddDays)));
        Assert.That((await service.GetOverviewAsync(Guid.NewGuid(), Today)).Prediction!.CycleSampleCount, Is.Zero);
        await Assert.ThrowsAsync<CycleConflictException>(() => service.SaveSettingsAsync(Owner, new(29, 6, 4, false)));
        Assert.That(repo.Profiles[Owner].UseAutomaticPrediction, Is.True);
        await service.SaveSettingsAsync(Owner, new(28, 7, 4, false));
        Assert.That(period.ExpectedEndDate, Is.EqualTo(Today.AddDays(4)), "Switching modes does not rewrite an already started period");
        Assert.That((await service.GetOverviewAsync(Owner, Today)).Prediction!.EffectivePeriodLength, Is.EqualTo(4));
        await service.SaveSettingsAsync(Owner, new(28, 8, 4, true));
        await service.DeletePeriodAsync(Owner, repo.Periods.MinBy(p => p.StartDate)!.Id, 9);
        await service.DeletePeriodAsync(Owner, repo.Periods.MinBy(p => p.StartDate)!.Id, 10);
        var fallback = (await service.GetOverviewAsync(Owner, Today)).Prediction!;
        Assert.That(fallback.UseAutomaticPrediction, Is.True);
        Assert.That(fallback.IsAutomaticPredictionActive, Is.False);
        Assert.That(fallback.EffectiveCycleLength, Is.EqualTo(28));
        Assert.That(period.ExpectedEndDate, Is.EqualTo(Today.AddDays(4)));
    }

    [Test]
    public async Task AutomaticEnd_HappensOnlyAfterLastDay_WithoutRequiringAStopOrChangingRevision()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SaveSettingsAsync(Owner, new(28, 0, 5));
        var started = await service.StartPeriodAsync(Owner, new(Today, 1));
        var lastDayService = new CycleService(repo, new Clock(4));
        var lastDay = await lastDayService.GetPeriodAsync(Owner, started.PeriodId!.Value);
        Assert.That(lastDay.Period.EndDate, Is.Null);
        Assert.That(lastDay.Period.IsAutomaticallyEnded, Is.False);
        Assert.That((await lastDayService.GetStatisticsAsync(Owner)).CompletedPeriodCount, Is.Zero);
        var nextDayService = new CycleService(repo, new Clock(5));
        var ended = await nextDayService.GetPeriodAsync(Owner, started.PeriodId!.Value);
        Assert.That(ended.Period.EndDate, Is.EqualTo(Today.AddDays(4)));
        Assert.That(ended.Period.IsAutomaticallyEnded, Is.True);
        Assert.That(ended.Revision, Is.EqualTo(2));
        Assert.That((await nextDayService.GetOverviewAsync(Owner, Today.AddDays(5))).StoppablePeriod, Is.Null);
        Assert.That((await nextDayService.GetStatisticsAsync(Owner)).CompletedPeriodCount, Is.EqualTo(1));
        Assert.That(repo.Saves, Is.EqualTo(2), "Automatic completion is resolved from the persisted length, without read-side writes");
        Assert.That((await service.GetPeriodAsync(Owner, started.PeriodId!.Value)).Period.EndDate, Is.Null,
            "Looking at a future date must not end a period before the actual clock passes its last day");
    }

    [TestCase(2)]
    [TestCase(7)]
    public async Task ManualEnd_OverridesAutomaticEndAndSurvivesLengthChanges(int lastOffset)
    {
        var repo = new MemoryRepository(); var service = Service(repo); var start = Today.AddDays(-15);
        await service.SaveSettingsAsync(Owner, new(28, 0, 5));
        var started = await service.StartPeriodAsync(Owner, new(start, 1));
        Assert.That((await service.GetPeriodAsync(Owner, started.PeriodId!.Value)).Period.EndDate, Is.EqualTo(start.AddDays(4)));
        await service.SavePeriodAsync(Owner, started.PeriodId, new(start, start.AddDays(lastOffset), 2));
        await service.SaveSettingsAsync(Owner, new(28, 3, 7));
        var read = await service.GetPeriodAsync(Owner, started.PeriodId!.Value);
        Assert.That(read.Period.EndDate, Is.EqualTo(start.AddDays(lastOffset)));
        Assert.That(read.Period.IsAutomaticallyEnded, Is.False);
        Assert.That(read.Period.ExpectedEndDate, Is.EqualTo(start.AddDays(4)));
        Assert.That((await service.GetStatisticsAsync(Owner)).AveragePeriodLength, Is.EqualTo(lastOffset + 1));
    }

    [Test]
    public async Task BackfilledStarts_AutomaticallyCompleteAndMakeHybridHistoryAvailable()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SaveSettingsAsync(Owner, new(28, 0, 5));
        for (int i = 0; i < 4; i++) await service.StartPeriodAsync(Owner, new(Today.AddDays(-100 + i * 28), i + 1));
        var history = await service.GetPeriodsAsync(Owner, 1);
        Assert.That(history.Items.All(p => p.IsAutomaticallyEnded && p.EndDate == p.StartDate.AddDays(4)), Is.True);
        var stats = await service.GetStatisticsAsync(Owner);
        Assert.That(stats.CompletedPeriodCount, Is.EqualTo(4));
        Assert.That(stats.CompletedCycleCount, Is.EqualTo(3));
        Assert.That(stats.AveragePeriodLength, Is.EqualTo(5));
        var overview = await service.GetOverviewAsync(Owner, Today);
        Assert.That(overview.Prediction!.CanUseAutomaticPrediction, Is.True);
        Assert.That(overview.Prediction.SuggestedCycleLength, Is.EqualTo(28));
        Assert.That((await service.GetStatisticsAsync(Guid.NewGuid())).CompletedPeriodCount, Is.Zero);
        await service.SaveSettingsAsync(Owner, new(28, 5, 5, true));
        Assert.That((await service.GetOverviewAsync(Owner, Today)).Prediction!.IsAutomaticPredictionActive, Is.True);
        await service.SaveSettingsAsync(Owner, new(28, 6, 7, false));
        Assert.That((await service.GetPeriodsAsync(Owner, 1)).Items.All(p => p.EndDate == p.StartDate.AddDays(4)), Is.True);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task HistoricalPeriod_CanBeStoppedOnSelectedDay_AfterAutomaticOrManualCompletion(bool manual)
    {
        var repo = new MemoryRepository(); var service = Service(repo); var start = Today.AddDays(-80);
        await service.SaveSettingsAsync(Owner, new(26, 0, 5));
        var saved = await service.StartPeriodAsync(Owner, new(start, 1));
        if (manual) saved = await service.SavePeriodAsync(Owner, saved.PeriodId, new(start, start.AddDays(4), saved.Revision));
        var newer = await service.StartPeriodAsync(Owner, new(Today, saved.Revision));
        var selected = await service.GetOverviewAsync(Owner, start.AddDays(3));
        Assert.That(selected.StoppablePeriod!.Id, Is.EqualTo(saved.PeriodId), "Use the period on the selected date, not the newest period today");
        await service.StopPeriodAsync(Owner, selected.StoppablePeriod.Id, new(start.AddDays(3), newer.Revision));
        var corrected = await service.GetPeriodAsync(Owner, saved.PeriodId!.Value);
        Assert.That(corrected.Period.EndDate, Is.EqualTo(start.AddDays(2)));
        Assert.That(corrected.Period.IsAutomaticallyEnded, Is.False);
        Assert.That((await service.GetPeriodAsync(Owner, newer.PeriodId!.Value)).Period.EndDate, Is.Null);
        Assert.That((await service.GetOverviewAsync(Owner, start.AddDays(3))).StoppablePeriod, Is.Null);
        Assert.That((await service.GetOverviewAsync(Owner, start)).StoppablePeriod, Is.Null, "Stop is the first non-bleeding day and cannot precede the start");
        Assert.That((await service.GetOverviewAsync(Guid.NewGuid(), start.AddDays(3))).StoppablePeriod, Is.Null);
    }

    [TestCase(-10)]
    [TestCase(10)]
    [TestCase(45)]
    public async Task Events_CanBeSavedOutsideMenstruation_OnPastOrFutureDates_WithoutCreatingPeriods(int offset)
    {
        var repo = new MemoryRepository(); var service = Service(repo); var date = Today.AddDays(offset);
        await service.SaveDayAsync(Owner, date, new(CycleSymptom.Headache, null, 0,
            [CycleMood.Happy, CycleMood.Energetic], Note: "Begivenheder på en valgfri dag æøå"));
        var overview = await service.GetOverviewAsync(Owner, date);
        Assert.That(overview.Period, Is.Null);
        Assert.That(overview.Symptoms, Is.EqualTo(CycleSymptom.Headache));
        Assert.That(overview.Moods, Is.EqualTo(new[] { CycleMood.Happy, CycleMood.Energetic }));
        Assert.That(overview.Note, Is.EqualTo("Begivenheder på en valgfri dag æøå"));
        var calendar = (await service.GetCalendarAsync(Owner, date.AddDays(-1), date.AddDays(1))).Single();
        Assert.That(calendar.Date, Is.EqualTo(date));
        Assert.That(calendar.HasNote, Is.True);
        Assert.That(calendar.Menstruation, Is.False);
        Assert.That((await service.GetStatisticsAsync(Owner)).CompletedPeriodCount, Is.Zero);
        Assert.That(await service.GetCalendarAsync(Guid.NewGuid(), date, date), Is.Empty);
        await Assert.ThrowsAsync<CycleConflictException>(() => service.SaveDayAsync(Owner, date, new(0, null, 0, Note: "Forældet")));
        Assert.That((await service.GetOverviewAsync(Owner, date)).Note, Is.EqualTo(overview.Note));
        await service.SaveDayAsync(Owner, date, new(0, null, 1, []));
        Assert.That(await service.GetCalendarAsync(Owner, date, date), Is.Empty);
        Assert.That(repo.Periods, Is.Empty);
    }

    [Test]
    public async Task SymptomOutlook_FindsRepeatedExactCycleDay_AndKeepsMissingDaysUnknown()
    {
        var repo = SymptomHistory([CycleSymptom.Headache | CycleSymptom.Cramps, CycleSymptom.Headache,
            CycleSymptom.Headache, null, CycleSymptom.Bloating]);
        var outlook = await Service(repo).GetSymptomOutlookAsync(Owner);
        Assert.That(outlook.Date, Is.EqualTo(Today.AddDays(1)));
        Assert.That(outlook.CycleDay, Is.EqualTo(4));
        Assert.That(outlook.ObservedCycleCount, Is.EqualTo(4), "An unlogged day is not a symptom-free observation");
        Assert.That(outlook.Patterns, Is.EqualTo(new[] { new CycleSymptomPatternResponse(CycleSymptom.Headache, 3) }));
        Assert.That(repo.Saves, Is.Zero, "An outlook never creates events or changes revisions");
        Assert.That(repo.Profiles[Owner].Revision, Is.EqualTo(1));
        Assert.That((await Service(repo).GetOverviewAsync(Owner, Today.AddDays(1))).Symptoms, Is.EqualTo(CycleSymptom.None));
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    public async Task SymptomOutlook_RequiresThreeDistinctPreviousCycles(int count)
    {
        var repo = SymptomHistory(Enumerable.Repeat<CycleSymptom?>(CycleSymptom.Headache, count).ToArray());
        Assert.That((await Service(repo).GetSymptomOutlookAsync(Owner)).Patterns, Is.Empty);
    }

    [Test]
    public async Task SymptomOutlook_DoesNotLearnFromOtherUsersAdjacentDaysOrCurrentAndFutureEntries()
    {
        var repo = SymptomHistory([CycleSymptom.Headache, CycleSymptom.Headache, null, null]);
        foreach (var period in repo.Periods)
        {
            repo.Days.Add(new(Owner, period.StartDate.AddDays(2), CycleSymptom.Headache, null));
            repo.Days.Add(new(Guid.NewGuid(), period.StartDate.AddDays(3), CycleSymptom.Headache, null));
        }
        repo.Days.Add(new(Owner, Today.AddDays(1), CycleSymptom.Headache, null));
        repo.Days.Add(new(Owner, Today.AddDays(29), CycleSymptom.Headache, null));
        var result = await Service(repo).GetSymptomOutlookAsync(Owner);
        Assert.That(result.ObservedCycleCount, Is.EqualTo(2));
        Assert.That(result.Patterns, Is.Empty);
        Assert.That((await Service(repo).GetSymptomOutlookAsync(Guid.NewGuid())).Patterns, Is.Empty);
    }

    [Test]
    public async Task SymptomOutlook_UsesOnlySixMostRecentCompletedCycles()
    {
        var repo = SymptomHistory([CycleSymptom.Headache, CycleSymptom.Headache, CycleSymptom.Cramps,
            CycleSymptom.Cramps, CycleSymptom.Cramps, CycleSymptom.Cramps, CycleSymptom.Headache, CycleSymptom.Headache]);
        var result = await Service(repo).GetSymptomOutlookAsync(Owner);
        Assert.That(result.ObservedCycleCount, Is.EqualTo(6));
        Assert.That(result.Patterns, Is.EqualTo(new[] { new CycleSymptomPatternResponse(CycleSymptom.Cramps, 4) }));
    }

    [Test]
    public async Task SymptomOutlook_RefreshesAfterHistoricalEventIsCleared()
    {
        var repo = SymptomHistory([CycleSymptom.Headache, CycleSymptom.Headache, CycleSymptom.Headache]);
        var service = Service(repo);
        Assert.That((await service.GetSymptomOutlookAsync(Owner)).Patterns, Has.Count.EqualTo(1));
        await service.SaveDayAsync(Owner, repo.Days[0].Date, new(0, null, 1));
        Assert.That((await service.GetSymptomOutlookAsync(Owner)).Patterns, Is.Empty);
    }

    [Test]
    public async Task SymptomOutlook_RecalculatesAfterPeriodStartCorrection()
    {
        var repo = SymptomHistory([CycleSymptom.Headache, CycleSymptom.Headache, CycleSymptom.Headache]);
        var service = Service(repo); var period = repo.Periods.Skip(1).First();
        Assert.That((await service.GetSymptomOutlookAsync(Owner)).Patterns, Has.Count.EqualTo(1));
        await service.SavePeriodAsync(Owner, period.Id, new(period.StartDate.AddDays(1), period.EndDate, 1));
        Assert.That((await service.GetSymptomOutlookAsync(Owner)).Patterns, Is.Empty);
    }

    [Test]
    public async Task SymptomOutlook_UsesProjectedCycleBoundaryConsistentWithCalendar()
    {
        var repo = SymptomHistory([], Today.AddDays(-27));
        var current = repo.Periods.Single();
        for (int i = 1; i <= 3; i++)
        {
            var start = current.StartDate.AddDays(-28 * i);
            repo.Periods.Add(new(Owner, start, start.AddDays(4)));
            repo.Days.Add(new(Owner, start, CycleSymptom.Cramps, null));
        }
        var service = Service(repo); var outlook = await service.GetSymptomOutlookAsync(Owner);
        var tomorrow = (await service.GetCalendarAsync(Owner, Today.AddDays(1), Today.AddDays(1))).Single();
        Assert.That(tomorrow.IsEstimate, Is.True);
        Assert.That(outlook.CycleDay, Is.EqualTo(tomorrow.CycleDay).And.EqualTo(1));
        Assert.That(outlook.Patterns, Is.EqualTo(new[] { new CycleSymptomPatternResponse(CycleSymptom.Cramps, 3) }));
    }

    [Test]
    public async Task SymptomOutlook_DoesNotUseDayFromNextCycleWhenPriorCycleWasShorter()
    {
        var repo = SymptomHistory([]); var current = repo.Periods.Single().StartDate;
        for (int i = 1; i <= 3; i++)
        {
            var start = current.AddDays(-3 * i);
            repo.Periods.Add(new(Owner, start, start));
            repo.Days.Add(new(Owner, start.AddDays(3), CycleSymptom.Headache, null));
        }
        var outlook = await Service(repo).GetSymptomOutlookAsync(Owner);
        Assert.That(outlook.ObservedCycleCount, Is.Zero);
        Assert.That(outlook.Patterns, Is.Empty);
    }

    [Test]
    public async Task SymptomOutlook_ReportsMultipleSymptomsSeparately_WithThreeOfSixObservations()
    {
        var repo = SymptomHistory([CycleSymptom.Headache | CycleSymptom.Cramps, CycleSymptom.Headache | CycleSymptom.Cramps,
            CycleSymptom.Headache | CycleSymptom.Cramps, CycleSymptom.Cramps, CycleSymptom.Bloating, CycleSymptom.Bloating]);
        var result = await Service(repo).GetSymptomOutlookAsync(Owner);
        Assert.That(result.Patterns, Is.EqualTo(new[] { new CycleSymptomPatternResponse(CycleSymptom.Cramps, 4),
            new CycleSymptomPatternResponse(CycleSymptom.Headache, 3) }));
    }

    private static MemoryRepository SymptomHistory(CycleSymptom?[] observations, DateOnly? currentStart = null)
    {
        var repo = new MemoryRepository(); var start = currentStart ?? Today.AddDays(-2);
        var profile = new CycleProfile(Owner); profile.ConfigurePrediction(28, 5, false); repo.Profiles.Add(Owner, profile);
        var current = new MenstrualPeriod(Owner, start, null); current.SetExpectedDuration(5); repo.Periods.Add(current);
        for (int i = 0; i < observations.Length; i++)
        {
            var priorStart = start.AddDays(-28 * (i + 1));
            repo.Periods.Add(new(Owner, priorStart, priorStart.AddDays(4)));
            if (observations[i] is { } symptoms) repo.Days.Add(new(Owner, priorStart.AddDays(3), symptoms, null));
        }
        return repo;
    }

    [Test]
    public async Task LatestRecordedStart_CompletesPreviousCycle_WhileNewPeriodIsOngoing()
    {
        var repo = new MemoryRepository(); var service = Service(repo);
        await service.SaveSettingsAsync(Owner, new(30, 0, 5, true));
        for (int i = 0; i < 3; i++)
        {
            var start = Today.AddDays(-84 + i * 28);
            await service.SavePeriodAsync(Owner, null, new(start, start.AddDays(4), i + 1));
        }
        var current = await service.StartPeriodAsync(Owner, new(Today, 4));
        var stats = await service.GetStatisticsAsync(Owner);
        Assert.That(stats.CompletedCycleCount, Is.EqualTo(3));
        Assert.That(stats.AverageCycleLength, Is.EqualTo(28));
        Assert.That(stats.CompletedPeriodCount, Is.EqualTo(3));
        var overview = await service.GetOverviewAsync(Owner, Today);
        Assert.That(overview.Period!.EndDate, Is.Null);
        Assert.That(overview.Prediction!.CycleSampleCount, Is.EqualTo(3));
        Assert.That(overview.Prediction.IsAutomaticPredictionActive, Is.True);
        Assert.That(overview.Prediction.EffectiveCycleLength, Is.EqualTo(28));
        Assert.That((await service.GetStatisticsAsync(Guid.NewGuid())).CompletedCycleCount, Is.Zero);
        await service.DeletePeriodAsync(Owner, current.PeriodId!.Value, 5);
        Assert.That((await service.GetStatisticsAsync(Owner)).CompletedCycleCount, Is.EqualTo(2));
        Assert.That((await service.GetOverviewAsync(Owner, Today)).Prediction!.IsAutomaticPredictionActive, Is.False);
    }

    private sealed class Clock(int days = 0) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new DateTimeOffset(2026, 11, 20, 12, 0, 0, TimeSpan.Zero).AddDays(days);
    }

    private sealed class MemoryRepository : ICycleRepository
    {
        public Dictionary<Guid, CycleProfile> Profiles { get; } = [];
        public List<MenstrualPeriod> Periods { get; } = [];
        public List<CycleDay> Days { get; } = [];
        public Task<IReadOnlyList<CycleSymptom>> GetSymptomObservationsAsync(Guid userId, DateOnly currentStart, int cycleDay, CancellationToken ct)
        {
            var starts = Periods.Where(p => p.UserId == userId && p.StartDate <= currentStart)
                .OrderByDescending(p => p.StartDate).Take(CycleSymptomPatterns.MaximumCycles + 1).Select(p => p.StartDate).Order().ToArray();
            var observations = starts.Zip(starts.Skip(1)).Where(c => c.Second.DayNumber - c.First.DayNumber >= cycleDay)
                .SelectMany(c => Days.Where(d => d.UserId == userId && d.Date == c.First.AddDays(cycleDay - 1))).Select(d => d.Symptoms).ToArray();
            return Task.FromResult<IReadOnlyList<CycleSymptom>>(observations);
        }
        public int Saves { get; private set; }
        public Task<CycleProfile?> GetProfileAsync(Guid userId, CancellationToken ct) => Task.FromResult(Profiles.GetValueOrDefault(userId));
        public Task<MenstrualPeriod?> GetLatestPeriodOnOrBeforeAsync(Guid userId, DateOnly date, CancellationToken ct) =>
            Task.FromResult(Periods.Where(p => p.UserId == userId && p.StartDate <= date).OrderByDescending(p => p.StartDate).FirstOrDefault());
        public Task<MenstrualPeriod?> GetPeriodAsync(Guid userId, Guid id, CancellationToken ct) => Task.FromResult(Periods.SingleOrDefault(p => p.UserId == userId && p.Id == id));
        public Task<IReadOnlyList<MenstrualPeriod>> GetPeriodsAsync(Guid userId, int page, CancellationToken ct) => Task.FromResult<IReadOnlyList<MenstrualPeriod>>(Periods.Where(p => p.UserId == userId).OrderByDescending(p => p.StartDate).Skip((page - 1) * 25).Take(26).ToList());
        public Task<IReadOnlyList<MenstrualPeriod>> GetPeriodsInRangeAsync(Guid userId, DateOnly from, DateOnly to, CancellationToken ct) => Task.FromResult<IReadOnlyList<MenstrualPeriod>>(Periods.Where(p => p.UserId == userId && p.StartDate <= to && (!(p.EndDate ?? p.ExpectedEndDate).HasValue || (p.EndDate ?? p.ExpectedEndDate) >= from)).ToList());
        public Task<DateOnly?> GetLatestStartAsync(Guid userId, CancellationToken ct) => Task.FromResult(Periods.Where(p => p.UserId == userId).OrderByDescending(p => p.StartDate).Select(p => (DateOnly?)p.StartDate).FirstOrDefault());
        public Task<CycleStatisticsResponse> GetStatisticsAsync(Guid userId, DateOnly today, CancellationToken ct)
        {
            var ordered = Periods.Where(p => p.UserId == userId && p.StartDate <= today).OrderBy(p => p.StartDate).Select(p => new { p.StartDate, EndDate = p.CompletedEnd(today) }).ToList();
            var lengths = ordered.Where(p => p.EndDate.HasValue).Select(p => p.EndDate!.Value.DayNumber - p.StartDate.DayNumber + 1).ToArray();
            var intervals = ordered.Zip(ordered.Skip(1))
                .Select(pair => pair.Second.StartDate.DayNumber - pair.First.StartDate.DayNumber).ToArray();
            return Task.FromResult(new CycleStatisticsResponse(lengths.Length, lengths.Length > 0 ? lengths.Average() : null,
                lengths.Length > 0 ? lengths.Min() : null, lengths.Length > 0 ? lengths.Max() : null,
                intervals.Length, intervals.Length > 0 ? intervals.Average() : null,
                intervals.Length > 0 ? intervals.Min() : null, intervals.Length > 0 ? intervals.Max() : null));
        }
        public Task<CyclePredictionHistory> GetPredictionHistoryAsync(Guid userId, DateOnly today, CancellationToken ct)
        {
            var ordered = Periods.Where(p => p.UserId == userId && p.StartDate <= today).OrderBy(p => p.StartDate).Select(p => new { p.StartDate, EndDate = p.CompletedEnd(today) }).ToList();
            var cycles = ordered.Zip(ordered.Skip(1))
                .Reverse().Take(6).Select(pair => pair.Second.StartDate.DayNumber - pair.First.StartDate.DayNumber).ToArray();
            var periods = ordered.Where(p => p.EndDate.HasValue).Reverse().Take(6)
                .Select(p => p.EndDate!.Value.DayNumber - p.StartDate.DayNumber + 1).ToArray();
            return Task.FromResult(new CyclePredictionHistory(cycles, periods));
        }
        public Task<bool> HasOverlapAsync(Guid userId, DateOnly start, DateOnly? end, Guid? exceptId, CancellationToken ct) => Task.FromResult(Periods.Any(p => p.UserId == userId && p.Id != exceptId && p.StartDate <= (end ?? DateOnly.MaxValue) && (!(p.EndDate ?? p.ExpectedEndDate).HasValue || (p.EndDate ?? p.ExpectedEndDate) >= start)));
        public Task<CycleDay?> GetDayAsync(Guid userId, DateOnly date, CancellationToken ct) => Task.FromResult(Days.SingleOrDefault(d => d.UserId == userId && d.Date == date));
        public Task<IReadOnlyList<CycleDay>> GetDaysAsync(Guid userId, DateOnly from, DateOnly to, CancellationToken ct) => Task.FromResult<IReadOnlyList<CycleDay>>(Days.Where(d => d.UserId == userId && d.Date >= from && d.Date <= to).ToList());
        public void AddProfile(CycleProfile profile) => Profiles.Add(profile.UserId, profile);
        public void AddPeriod(MenstrualPeriod period) => Periods.Add(period);
        public void RemovePeriod(MenstrualPeriod period) => Periods.Remove(period);
        public void AddDay(CycleDay day) => Days.Add(day);
        public void RemoveDay(CycleDay day) => Days.Remove(day);
        public Task SaveAsync(CancellationToken ct) { Saves++; return Task.CompletedTask; }
    }
}

using Fitplete.Domain.Cycle;

namespace Fitplete.Application.Cycle;

public sealed class CycleService(ICycleRepository repository, TimeProvider clock)
{
    private DateOnly Today
    {
        get
        {
            TimeZoneInfo zone;
            try { zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen"); }
            catch (TimeZoneNotFoundException) { zone = TimeZoneInfo.FindSystemTimeZoneById("Romance Standard Time"); }
            return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);
        }
    }

    public async Task<CycleOverviewResponse> GetOverviewAsync(Guid userId, DateOnly date, CancellationToken ct = default)
    {
        ValidateUser(userId);
        if (date == default) throw new ArgumentException("Angiv en dato.");
        var profile = await repository.GetProfileAsync(userId, ct);
        var latestPeriod = await repository.GetLatestPeriodOnOrBeforeAsync(userId, date, ct);
        var periods = await repository.GetPeriodsInRangeAsync(userId, date, date, ct);
        var day = await repository.GetDayAsync(userId, date, ct);
        var prediction = await GetPredictionAsync(userId, profile, ct);
        var selectedPeriod = periods.FirstOrDefault(p => p.EffectiveEnd(Today) >= date);
        var stoppable = selectedPeriod ?? (latestPeriod?.CompletedEnd(Today) is null ? latestPeriod : null);
        return new(profile?.Revision ?? 0, profile?.TypicalCycleLength, null, date,
            selectedPeriod is not null ? ToResponse(selectedPeriod) : null,
            day?.Symptoms ?? CycleSymptom.None, day?.Mood, Today, profile?.TypicalPeriodLength,
            stoppable is not null && stoppable.StartDate < date && date <= Today ? ToResponse(stoppable) : null,
            day?.Moods ?? [], day?.Bleeding, day?.Note, prediction);
    }

    public async Task<PeriodPageResponse> GetPeriodsAsync(Guid userId, int page, CancellationToken ct = default)
    {
        ValidateUser(userId);
        if (page is < 1 or > 1000) throw new ArgumentException("Vælg en side mellem 1 og 1000.");
        var periods = await repository.GetPeriodsAsync(userId, page, ct);
        return new(periods.Take(25).Select(ToResponse).ToList(), page, periods.Count > 25);
    }

    public Task<CycleStatisticsResponse> GetStatisticsAsync(Guid userId, CancellationToken ct = default)
    {
        ValidateUser(userId);
        return repository.GetStatisticsAsync(userId, Today, ct);
    }

    public async Task<CycleSymptomOutlookResponse> GetSymptomOutlookAsync(Guid userId, CancellationToken ct = default)
    {
        ValidateUser(userId);
        DateOnly tomorrow = Today.AddDays(1);
        var current = await repository.GetLatestPeriodOnOrBeforeAsync(userId, Today, ct);
        if (current is null) return new(tomorrow, null, 0, []);
        var calendar = await GetCalendarAsync(userId, tomorrow, tomorrow, ct);
        int? cycleDay = calendar.FirstOrDefault()?.CycleDay;
        if (cycleDay is null) return new(tomorrow, null, 0, []);
        var observations = await repository.GetSymptomObservationsAsync(userId, current.StartDate, cycleDay.Value, ct);
        return new(tomorrow, cycleDay, observations.Count, CycleSymptomPatterns.Find(observations));
    }

    public async Task<PeriodEditResponse> GetPeriodAsync(Guid userId, Guid id, CancellationToken ct = default)
    {
        ValidateUser(userId);
        var profile = await repository.GetProfileAsync(userId, ct);
        var period = await RequiredPeriodAsync(userId, id, ct);
        return new(ToResponse(period), profile?.Revision ?? 0);
    }

    public async Task<CycleMutationResponse> SaveSettingsAsync(Guid userId, SaveCycleSettingsRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var profile = await CheckRevisionAsync(userId, request.Revision, ct);
        var updated = profile ?? new CycleProfile(userId);
        var validation = new CycleProfile(userId);
        validation.ConfigurePrediction(request.TypicalCycleLength, request.TypicalPeriodLength, request.UseAutomaticPrediction);
        var prediction = await GetPredictionAsync(userId, validation, ct, includeSuggestions: request.UseAutomaticPrediction);
        updated.ConfigurePrediction(request.TypicalCycleLength, request.TypicalPeriodLength, request.UseAutomaticPrediction);
        if (prediction.EffectivePeriodLength is int days)
        {
            foreach (var legacy in await repository.GetPeriodsInRangeAsync(userId, Today, Today, ct))
            {
                if (legacy.EndDate is null && legacy.ExpectedEndDate is null &&
                    await repository.GetPeriodAsync(userId, legacy.Id, ct) is { } tracked)
                    tracked.SetExpectedDuration(days);
            }
        }
        return await CommitAsync(userId, profile, updated, null, ct);
    }

    public async Task<CycleMutationResponse> StartPeriodAsync(Guid userId, StartPeriodRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var profile = await CheckRevisionAsync(userId, request.Revision, ct);
        var prediction = await GetPredictionAsync(userId, profile, ct, includeSuggestions: false);
        if (!prediction.HasRequiredSettings)
            throw new ArgumentException("Angiv først både cykluslængde og menstruationslængde i cyklusindstillinger.");
        if (request.ReplacePeriodId.HasValue)
        {
            ValidatePastDate(request.StartDate);
            var period = await RequiredPeriodAsync(userId, request.ReplacePeriodId.Value, ct);
            if (request.StartDate < period.StartDate || request.StartDate > period.EffectiveEnd(Today))
                throw new ArgumentException("Starten kan kun flyttes inden for den valgte registrering.");
            var candidate = new MenstrualPeriod(userId, request.StartDate, null);
            candidate.SetExpectedDuration(prediction.EffectivePeriodLength!.Value);
            if (await repository.HasOverlapAsync(userId, candidate.StartDate, candidate.ExpectedEndDate, period.Id, ct))
                throw new ArgumentException("Datoerne overlapper en anden menstruation.");
            period.Update(request.StartDate, null);
            period.SetExpectedDuration(prediction.EffectivePeriodLength!.Value);
            return await CommitAsync(userId, profile, profile!, period.Id, ct);
        }
        return await SavePeriodAsync(userId, null, new(request.StartDate, null, request.Revision), ct);
    }

    public async Task<CycleMutationResponse> StopPeriodAsync(Guid userId, Guid id, StopPeriodRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidatePastDate(request.StopDate);
        await CheckRevisionAsync(userId, request.Revision, ct);
        var period = await RequiredPeriodAsync(userId, id, ct);
        if (request.StopDate <= period.StartDate)
            throw new ArgumentException("Slutdagen er den første dag uden menstruation og skal ligge efter startdagen.");
        return await SavePeriodAsync(userId, id, new(period.StartDate, request.StopDate.AddDays(-1), request.Revision), ct);
    }

    public async Task<CycleMutationResponse> SavePeriodAsync(Guid userId, Guid? id, SavePeriodRequest request, CancellationToken ct = default)
    {
        ValidateUser(userId);
        ArgumentNullException.ThrowIfNull(request);
        ValidatePastDate(request.StartDate);
        if (request.EndDate.HasValue) ValidatePastDate(request.EndDate.Value);
        var profile = await CheckRevisionAsync(userId, request.Revision, ct);
        var period = id.HasValue ? await RequiredPeriodAsync(userId, id.Value, ct) : null;
        var candidate = new MenstrualPeriod(userId, request.StartDate, request.EndDate);
        int? duration = period?.ExpectedEndDate is { } expected
            ? expected.DayNumber - period.StartDate.DayNumber + 1
            : (await GetPredictionAsync(userId, profile, ct, includeSuggestions: false)).EffectivePeriodLength;
        if (duration.HasValue) candidate.SetExpectedDuration(duration.Value);
        if (await repository.HasOverlapAsync(userId, candidate.StartDate, candidate.EndDate ?? candidate.ExpectedEndDate, id, ct))
            throw new ArgumentException("Datoerne overlapper en anden menstruation. Ret den eksisterende registrering først.");
        if (period is null)
        {
            period = candidate;
            repository.AddPeriod(period);
        }
        else
        {
            period.Update(request.StartDate, request.EndDate);
            if (period.ExpectedEndDate is null && duration.HasValue) period.SetExpectedDuration(duration.Value);
        }
        return await CommitAsync(userId, profile, profile ?? new CycleProfile(userId), period.Id, ct);
    }

    public async Task<CycleMutationResponse> DeletePeriodAsync(Guid userId, Guid id, int? revision, CancellationToken ct = default)
    {
        var profile = await CheckRevisionAsync(userId, revision, ct);
        var period = await RequiredPeriodAsync(userId, id, ct);
        repository.RemovePeriod(period);
        return await CommitAsync(userId, profile, profile ?? new CycleProfile(userId), null, ct);
    }

    public async Task<CycleMutationResponse> SaveDayAsync(Guid userId, DateOnly date, SaveCycleDayRequest request, CancellationToken ct = default)
    {
        ValidateUser(userId);
        ArgumentNullException.ThrowIfNull(request);
        if (date == default) throw new ArgumentException("Angiv en gyldig dato.");
        var candidate = new CycleDay(userId, date, request.Symptoms, request.Mood,
            request.Moods, request.Bleeding, request.Note);
        var profile = await CheckRevisionAsync(userId, request.Revision, ct);
        var day = await repository.GetDayAsync(userId, date, ct);
        if (!candidate.HasEntries)
        {
            if (day is not null) repository.RemoveDay(day);
        }
        else if (day is null) repository.AddDay(candidate);
        else day.Update(request.Symptoms, request.Mood, request.Moods, request.Bleeding, request.Note);
        return await CommitAsync(userId, profile, profile ?? new CycleProfile(userId), null, ct);
    }

    public async Task<IReadOnlyList<CycleCalendarResponse>> GetCalendarAsync(Guid userId, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        ValidateUser(userId);
        if (from == default || to < from || to.DayNumber - from.DayNumber > 365)
            throw new ArgumentException("Vælg et datointerval på højst 366 dage.");
        var profile = await repository.GetProfileAsync(userId, ct);
        var periods = await repository.GetPeriodsInRangeAsync(userId, from, to, ct);
        var prior = await repository.GetLatestPeriodOnOrBeforeAsync(userId, from, ct);
        var latest = await repository.GetLatestPeriodOnOrBeforeAsync(userId, to, ct);
        var result = new SortedDictionary<DateOnly, CycleCalendarResponse>();
        foreach (var period in periods)
        {
            int first = Math.Max(period.StartDate.DayNumber, from.DayNumber);
            int last = Math.Min(period.EffectiveEnd(Today).DayNumber, to.DayNumber);
            for (int day = first; day <= last; day++)
            {
                DateOnly date = DateOnly.FromDayNumber(day);
                bool projected = period.CompletedEnd(Today) is null && period.ExpectedEndDate.HasValue && date > period.StartDate;
                result[date] = new(date, true, false, CycleSymptom.None, null, projected);
            }
        }
        foreach (var day in await repository.GetDaysAsync(userId, from, to, ct))
        {
            result.TryGetValue(day.Date, out var current);
            result[day.Date] = new(day.Date, current?.Menstruation ?? false, false,
                day.Symptoms, day.Mood, current?.IsProjectedPeriod ?? false,
                day.Moods, day.Bleeding, day.Note is not null);
        }
        var prediction = await GetPredictionAsync(userId, profile, ct, includeSuggestions: false);
        return CycleCalendarProjection.Build(from, to, Today, prediction, periods, prior, latest, result);
    }

    private async Task<CyclePredictionResponse> GetPredictionAsync(Guid userId, CycleProfile? profile, CancellationToken ct, bool includeSuggestions = true)
    {
        var history = includeSuggestions || profile?.UseAutomaticPrediction == true
            ? await repository.GetPredictionHistoryAsync(userId, Today, ct) : new CyclePredictionHistory([], []);
        return CyclePredictionCalculator.Calculate(profile, history);
    }

    private async Task<CycleProfile?> CheckRevisionAsync(Guid userId, int? revision, CancellationToken ct)
    {
        ValidateUser(userId);
        if (!revision.HasValue || revision < 0) throw new ArgumentException("Angiv registreringens revision.");
        var profile = await repository.GetProfileAsync(userId, ct);
        if ((profile?.Revision ?? 0) != revision) throw new CycleConflictException();
        return profile;
    }

    private async Task<CycleMutationResponse> CommitAsync(Guid userId, CycleProfile? original, CycleProfile updated, Guid? periodId, CancellationToken ct)
    {
        if (original is null) repository.AddProfile(updated);
        else updated.AdvanceRevision();
        await repository.SaveAsync(ct);
        return new(updated.Revision, periodId);
    }

    private async Task<MenstrualPeriod> RequiredPeriodAsync(Guid userId, Guid id, CancellationToken ct) =>
        await repository.GetPeriodAsync(userId, id, ct) ?? throw new KeyNotFoundException("Registreringen blev ikke fundet.");

    private void ValidatePastDate(DateOnly date)
    {
        if (date == default || date > Today) throw new ArgumentException("Registreringer skal have en gyldig dato til og med i dag.");
    }

    private static void ValidateUser(Guid userId)
    {
        if (userId == Guid.Empty) throw new UnauthorizedAccessException("A valid user is required.");
    }

    private PeriodResponse ToResponse(MenstrualPeriod p) => new(p.Id, p.StartDate, p.CompletedEnd(Today), p.ExpectedEndDate, p.IsAutomaticallyEnded(Today));
}

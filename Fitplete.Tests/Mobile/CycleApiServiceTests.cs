using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Fitplete.Mobile.Models;
using Fitplete.Mobile.Services;
using Microsoft.Maui.Storage;

namespace Fitplete.Tests.Mobile;

[TestFixture]
public sealed class CycleApiServiceTests
{
    [Test]
    public async Task Stop_SendsSelectedFirstNonBleedingDateWithoutClientSideSubtraction()
    {
        Guid id = Guid.NewGuid();
        using var harness = new Harness(async request =>
        {
            Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
            Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo($"/api/cycle/periods/{id}/stop"));
            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
            Assert.That(body.RootElement.GetProperty("stopDate").GetString(), Is.EqualTo("2026-11-23"));
            Assert.That(body.RootElement.GetProperty("revision").GetInt32(), Is.EqualTo(8));
            return Json(new CycleSaveResult(9, id));
        });
        await harness.Account.LoginAsync(new LoginRequest());
        Assert.That((await harness.Cycle.StopPeriodAsync(id, new(new(2026, 11, 23), 8))).Revision, Is.EqualTo(9));
    }

    [TestCase("da-DK")]
    [TestCase("ar-SA")]
    public async Task Calendar_UsesAuthenticatedInvariantDates_AndHidesOldApiPredictions(string culture)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new(culture);
            DateOnly date = new(2026, 11, 20);
            using var harness = new Harness(request =>
            {
                Assert.That(request.Headers.Authorization!.Parameter, Is.EqualTo("access-test"));
                Assert.That(request.RequestUri!.Query, Is.EqualTo("?from=2026-11-20&to=2026-11-22"));
                object result = request.RequestUri.AbsolutePath switch
                {
                    "/api/meals" => Array.Empty<MealEntryItem>(),
                    "/api/workout-sessions/calendar" => Array.Empty<WorkoutCalendarEntryItem>(),
                    "/api/cycle/calendar" => new[] {
                        new CycleCalendarItem(date, true, false, CycleSymptomOption.Cramps | CycleSymptomOption.Headache, CycleMoodOption.Sad),
                        new CycleCalendarItem(date.AddDays(2), false, true, CycleSymptomOption.None, null) },
                    _ => throw new AssertionException("Unexpected route")
                };
                return Task.FromResult(Json(result));
            });
            await harness.Account.LoginAsync(new LoginRequest());
            var calendar = new FitpleteCalendarDataService(new NutritionCalendarDataService(new MealApiService(harness.Account)),
                new WorkoutSessionApiService(harness.Account), harness.Cycle);
            var entries = await calendar.GetEntriesAsync(date, date.AddDays(2));
            Assert.That(entries, Has.Count.EqualTo(1));
            Assert.That(entries.All(e => e.Area == CalendarArea.Cycle), Is.True);
            Assert.That(entries[0].Title, Is.EqualTo("Menstruation"));
            Assert.That(entries[0].Details, Does.Contain("Kramper").And.Contain("Hovedpine").And.Contain("Trist"));
            Assert.That(entries[0].IsEstimate, Is.False);
            Assert.That(entries.Any(e => e.IsEstimate), Is.False);
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }

    [Test]
    public async Task Day_SaveCarriesFlagsMoodAndExpectedRevision_WithoutRetryingConflict()
    {
        int calls = 0;
        using var harness = new Harness(async request =>
        {
            calls++;
            Assert.That(request.Method, Is.EqualTo(HttpMethod.Put));
            Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/api/cycle/days/2026-11-20"));
            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
            Assert.That(body.RootElement.GetProperty("symptoms").GetInt32(), Is.EqualTo(3));
            Assert.That(body.RootElement.GetProperty("mood").GetInt32(), Is.EqualTo(3));
            Assert.That(body.RootElement.GetProperty("revision").GetInt32(), Is.EqualTo(7));
            return new HttpResponseMessage(HttpStatusCode.Conflict) { Content = JsonContent.Create(new { detail = "Changed elsewhere" }) };
        });
        await harness.Account.LoginAsync(new LoginRequest());
        var error = await Assert.ThrowsAsync<ApiRequestException>(() => harness.Cycle.SaveDayAsync(new(2026, 11, 20),
            new(CycleSymptomOption.Cramps | CycleSymptomOption.Headache, CycleMoodOption.Sad, 7)));
        Assert.That(error!.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(calls, Is.EqualTo(1));
    }

    [Test]
    public async Task Delete_UsesRevisionAndRetainsReturnedRevision()
    {
        Guid id = Guid.NewGuid();
        using var harness = new Harness(request =>
        {
            Assert.That(request.Method, Is.EqualTo(HttpMethod.Delete));
            Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo($"/api/cycle/periods/{id}?revision=4"));
            return Task.FromResult(Json(new CycleSaveResult(5, null)));
        });
        await harness.Account.LoginAsync(new LoginRequest());
        Assert.That((await harness.Cycle.DeletePeriodAsync(id, 4)).Revision, Is.EqualTo(5));
    }

    [Test]
    public async Task Diary_SaveAndRead_PreserveMultipleMoodsBleedingAndDanishNote()
    {
        using var harness = new Harness(async request =>
        {
            if (request.Method == HttpMethod.Put)
            {
                using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
                Assert.That(body.RootElement.GetProperty("moods").EnumerateArray().Select(m => m.GetInt32()), Is.EqualTo(new[] { 2, 7 }));
                Assert.That(body.RootElement.GetProperty("bleeding").GetInt32(), Is.EqualTo(3));
                Assert.That(body.RootElement.GetProperty("note").GetString(), Is.EqualTo("Æble, ømhed og gåtur"));
                return Json(new CycleSaveResult(2, null));
            }
            return Json(new Fitplete.Application.Cycle.CycleOverviewResponse(2, null, null, new(2026, 11, 20), null,
                Fitplete.Domain.Cycle.CycleSymptom.Cramps, Fitplete.Domain.Cycle.CycleMood.Happy, new(2026, 11, 20),
                Moods: [Fitplete.Domain.Cycle.CycleMood.Happy, Fitplete.Domain.Cycle.CycleMood.Energetic],
                Bleeding: Fitplete.Domain.Cycle.CycleBleeding.Medium, Note: "Æble, ømhed og gåtur"));
        });
        await harness.Account.LoginAsync(new LoginRequest());
        await harness.Cycle.SaveDayAsync(new(2026, 11, 20), new(CycleSymptomOption.Cramps, null, 1,
            [CycleMoodOption.Happy, CycleMoodOption.Energetic], CycleBleedingOption.Medium, "Æble, ømhed og gåtur"));
        var read = await harness.Cycle.GetAsync(new(2026, 11, 20));
        Assert.That(read.Moods, Is.EqualTo(new[] { CycleMoodOption.Happy, CycleMoodOption.Energetic }));
        Assert.That(read.Note, Is.EqualTo("Æble, ømhed og gåtur"));
        Assert.That(CycleLabels.DaySummary(read.Symptoms, read.Mood, read.Moods, read.Bleeding, true),
            Is.EqualTo("Blødning: Middel · Kramper · Humør: Glad, Energisk · Dagsnote"));
    }

    [Test]
    public async Task Calendar_PreservesForecastAndCycleMetadata_WithoutCreatingDailyEvents()
    {
        DateOnly date = new(2026, 12, 18);
        using var harness = new Harness(request =>
        {
            object response = request.RequestUri!.AbsolutePath switch
            {
                "/api/meals" => Array.Empty<MealEntryItem>(),
                "/api/workout-sessions/calendar" => Array.Empty<WorkoutCalendarEntryItem>(),
                "/api/cycle/calendar" => new[] {
                    new CycleCalendarItem(date, true, true, 0, null, CycleDay: 1, IsCycleDayEstimated: true),
                    new CycleCalendarItem(date.AddDays(5), false, false, 0, null, CycleDay: 6, IsCycleDayEstimated: true) },
                _ => throw new AssertionException("Unexpected route")
            };
            return Task.FromResult(Json(response));
        });
        await harness.Account.LoginAsync(new LoginRequest());
        var calendar = new FitpleteCalendarDataService(new NutritionCalendarDataService(new MealApiService(harness.Account)),
            new WorkoutSessionApiService(harness.Account), harness.Cycle);
        var entries = await calendar.GetEntriesAsync(date, date.AddDays(5));
        Assert.That(entries[0].IsMenstruationDay, Is.True);
        Assert.That(entries[0].IsEstimate, Is.True);
        Assert.That(entries[0].Title, Is.EqualTo("Forventet menstruation"));
        Assert.That(entries[1].CycleDay, Is.EqualTo(6));
        Assert.That(entries[1].IsMetadataOnly, Is.True);
        Assert.That(entries.All(e => !e.HasRecordedCycleEvents), Is.True);
    }

    [Test]
    public void SettingsForm_RequiresCycleLengthAndPeriodLength()
    {
        var form = new CycleSettingsForm();
        var errors = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        Assert.That(System.ComponentModel.DataAnnotations.Validator.TryValidateObject(form,
            new System.ComponentModel.DataAnnotations.ValidationContext(form), errors, true), Is.False);
        Assert.That(errors.SelectMany(e => e.MemberNames), Does.Contain(nameof(form.TypicalCycleLength)).And.Contain(nameof(form.TypicalPeriodLength)));
    }

    [Test]
    public async Task SettingsSave_SendsExplicitAutomaticPreferenceWithManualLengthsAndRevision()
    {
        using var harness = new Harness(async request =>
        {
            Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/api/cycle/settings"));
            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
            Assert.That(body.RootElement.GetProperty("useAutomaticPrediction").GetBoolean(), Is.True);
            Assert.That(body.RootElement.GetProperty("typicalCycleLength").GetInt32(), Is.EqualTo(28));
            Assert.That(body.RootElement.GetProperty("typicalPeriodLength").GetInt32(), Is.EqualTo(4));
            Assert.That(body.RootElement.GetProperty("revision").GetInt32(), Is.EqualTo(7));
            return Json(new CycleSaveResult(8, null));
        });
        await harness.Account.LoginAsync(new LoginRequest());
        Assert.That((await harness.Cycle.SaveSettingsAsync(new(28, 7, 4, true))).Revision, Is.EqualTo(8));
    }

    [Test]
    public async Task SymptomOutlook_ReadsAuthenticatedPersonalPatternsAndEvidence()
    {
        using var harness = new Harness(request =>
        {
            Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
            Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/api/cycle/symptom-outlook"));
            Assert.That(request.Headers.Authorization!.Parameter, Is.EqualTo("access-test"));
            return Task.FromResult(Json(new Fitplete.Application.Cycle.CycleSymptomOutlookResponse(new(2026, 11, 21), 4, 5,
                [new(Fitplete.Domain.Cycle.CycleSymptom.Headache, 3)])));
        });
        await harness.Account.LoginAsync(new LoginRequest());
        var outlook = await harness.Cycle.GetSymptomOutlookAsync();
        Assert.That(outlook.CycleDay, Is.EqualTo(4));
        Assert.That(outlook.ObservedCycleCount, Is.EqualTo(5));
        Assert.That(outlook.Patterns.Single().Symptom, Is.EqualTo(CycleSymptomOption.Headache));
        Assert.That(outlook.Patterns.Single().Occurrences, Is.EqualTo(3));
    }

    private static HttpResponseMessage Json(object value) => new(HttpStatusCode.OK) { Content = JsonContent.Create(value, value.GetType()) };
    private sealed class Harness : IDisposable
    {
        private readonly HttpClient _http;
        public AccountApiService Account { get; }
        public CycleApiService Cycle { get; }
        public Harness(Func<HttpRequestMessage, Task<HttpResponseMessage>> send)
        {
            _http = new(new Handler(request => request.RequestUri!.AbsolutePath == "/api/account/login"
                ? Task.FromResult(Json(new LoginSessionResponse { User = new UserProfile { Id = Guid.NewGuid(), UserName = "CycleTest" },
                    AccessToken = "access-test", RefreshToken = "refresh-test" })) : send(request))) { BaseAddress = new("https://localhost:7095/") };
            Account = new(_http, new Storage(), TimeProvider.System); Cycle = new(Account);
        }
        public void Dispose() => _http.Dispose();
    }
    private sealed class Handler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    { protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) => send(request); }
    private sealed class Storage : ISecureStorage
    {
        private readonly Dictionary<string, string> _values = [];
        public Task<string?> GetAsync(string key) => Task.FromResult(_values.GetValueOrDefault(key));
        public Task SetAsync(string key, string value) { _values[key] = value; return Task.CompletedTask; }
        public bool Remove(string key) => _values.Remove(key);
        public void RemoveAll() => _values.Clear();
    }
}

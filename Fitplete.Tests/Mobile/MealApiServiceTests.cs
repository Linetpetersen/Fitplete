using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Fitplete.Mobile.Models;
using Fitplete.Mobile.Services;
using Microsoft.Maui.Storage;

namespace Fitplete.Tests.Mobile;

[TestFixture]
public sealed class MealApiServiceTests
{
    [TestCase("da-DK")]
    [TestCase("ar-SA")]
    public async Task DayAndCalendar_UseInvariantDatesAndDanishLabels(string culture)
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            DateOnly date = new(2026, 11, 12);
            using var harness = new Harness(request =>
            {
                Assert.That(request.Headers.Authorization!.Parameter, Is.EqualTo("access-one"));
                if (request.RequestUri!.AbsolutePath.EndsWith("/day", StringComparison.Ordinal))
                {
                    Assert.That(request.RequestUri.Query, Is.EqualTo("?date=2026-11-12"));
                    return Task.FromResult(Json(new MealDayItem { Date = date }));
                }
                Assert.That(request.RequestUri.Query, Is.EqualTo("?from=2026-11-12&to=2026-11-13"));
                return Task.FromResult(Json(new[] { new MealEntryItem
                {
                    Date = date, MealType = MobileMealType.Dinner, ItemType = MobileMealItemType.Recipe,
                    NameSnapshot = "Grød", Amount = 1.5m, IsConsumed = true,
                    Nutrition = new MealNutritionValues { Calories = 277.5m }
                } }));
            });
            await harness.Account.LoginAsync(new LoginRequest());
            Assert.That((await harness.Meals.GetDayAsync(date)).Date, Is.EqualTo(date));

            var entries = await new NutritionCalendarDataService(harness.Meals).GetEntriesAsync(date, date.AddDays(1));

            Assert.That(entries.Single(), Is.EqualTo(new CalendarEntry(date, CalendarArea.Nutrition,
                "Grød", "1,5 portioner · 277,5 kcal", 277.5m)));
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }

    [Test]
    public async Task Calendar_PreservesAllMealTypesAndHistoricalStatusesForDayTotal()
    {
        DateOnly date = new(2026, 11, 20);
        MealEntryItem[] meals = Enum.GetValues<MobileMealType>()
            .SelectMany(type => new[] { false, true }.Select(consumed => new MealEntryItem
            {
                Date = date, MealType = type, IsConsumed = consumed,
                NameSnapshot = "Gemte næringsværdier", Amount = 100m,
                Nutrition = new MealNutritionValues { Calories = 293.125m }
            })).ToArray();
        using var harness = new Harness(_ => Task.FromResult(Json(meals)));
        await harness.Account.LoginAsync(new LoginRequest());

        var entries = await new NutritionCalendarDataService(harness.Meals).GetEntriesAsync(date, date);

        Assert.Multiple(() =>
        {
            Assert.That(entries, Has.Count.EqualTo(8));
            Assert.That(entries.Sum(entry => entry.Calories ?? 0m), Is.EqualTo(2345m));
            Assert.That(entries.All(entry => entry.Title == "Gemte næringsværdier"), Is.True);
        });
    }

    [Test]
    public async Task Calendar_FetchesAgainAndDoesNotRetainEntriesForNextResponse()
    {
        int reads = 0;
        using var harness = new Harness(request => Task.FromResult(Json(++reads == 1
            ? new[] { new MealEntryItem { Date = new DateOnly(2026, 11, 12), NameSnapshot = "Private meal" } }
            : Array.Empty<MealEntryItem>())));
        await harness.Account.LoginAsync(new LoginRequest());
        var calendar = new NutritionCalendarDataService(harness.Meals);
        DateOnly date = new(2026, 11, 12);

        Assert.That(await calendar.GetEntriesAsync(date, date), Has.Count.EqualTo(1));
        Assert.That(await calendar.GetEntriesAsync(date, date), Is.Empty);
        using var canceled = new CancellationTokenSource();
        canceled.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(() => calendar.GetEntriesAsync(date, date, canceled.Token));
        Assert.That(reads, Is.EqualTo(2));
    }

    [Test]
    public async Task Create_SendsDateDecimalAmountAndConsumedStatus_AndDeleteAcceptsNoContent()
    {
        Guid source = Guid.NewGuid();
        Guid id = Guid.NewGuid();
        using var harness = new Harness(async request =>
        {
            if (request.Method == HttpMethod.Delete) return new HttpResponseMessage(HttpStatusCode.NoContent);
            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
            Assert.That(body.RootElement.GetProperty("date").GetString(), Is.EqualTo("2026-11-12"));
            Assert.That(body.RootElement.GetProperty("amount").GetDecimal(), Is.EqualTo(1.125m));
            Assert.That(body.RootElement.GetProperty("sourceId").GetGuid(), Is.EqualTo(source));
            Assert.That(body.RootElement.GetProperty("isConsumed").GetBoolean(), Is.True);
            return Json(new MealEntryItem { Id = id, NameSnapshot = "Frozen name", IsConsumed = true });
        });
        await harness.Account.LoginAsync(new LoginRequest());

        var result = await harness.Meals.CreateAsync(new CreateMobileMealRequest(
            new DateOnly(2026, 11, 12), MobileMealType.Dinner, MobileMealItemType.Recipe, source, 1.125m, true));
        await harness.Meals.DeleteAsync(result.Id);

        Assert.That(result.NameSnapshot, Is.EqualTo("Frozen name"));
        Assert.That(result.IsConsumed, Is.True);
    }

    private static HttpResponseMessage Json<T>(T value) => new(HttpStatusCode.OK) { Content = JsonContent.Create(value) };
    [Test]
    public async Task Catalog_TooShortSearch_DoesNotContactServerOrLoadCatalog()
    {
        using var harness = new Harness(_ => throw new AssertionException("Short searches must not send HTTP requests."));
        var catalog = new MealCatalogApiService(harness.Account);
        Assert.That(await catalog.SearchAsync("  "), Is.Empty);
        Assert.That(await catalog.SearchAsync("h"), Is.Empty);
    }

    [Test]
    public async Task Catalog_SearchEscapesInputAndLimitsResultRequest()
    {
        using var harness = new Harness(request =>
        {
            Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/api/meal-catalog/search"));
            Assert.That(request.RequestUri.Query, Is.EqualTo("?q=Hav%20%26%20ris%2F%2B&take=25"));
            return Task.FromResult(Json(Array.Empty<MealCatalogItem>()));
        });
        await harness.Account.LoginAsync(new LoginRequest());
        Assert.That(await new MealCatalogApiService(harness.Account).SearchAsync("  Hav & ris/+  ", 999), Is.Empty);
    }

    [TestCase("da-DK")]
    [TestCase("ar-SA")]
    public async Task CombinedCalendar_FetchesBothRangesAndRefreshesWithoutKeepingOldUserEntries(string culture)
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            DateOnly date = new(2026, 11, 17);
            int mealReads = 0, trainingReads = 0;
            using var harness = new Harness(request =>
            {
                Assert.That(request.Headers.Authorization!.Parameter, Is.EqualTo("access-one"));
                Assert.That(request.RequestUri!.Query, Is.EqualTo("?from=2026-11-17&to=2026-11-23"));
                if (request.RequestUri.AbsolutePath == "/api/meals")
                {
                    ++mealReads;
                    return Task.FromResult(Json(mealReads == 1
                        ? new[] { new MealEntryItem { Date = date, NameSnapshot = "Havregryn", Amount = 100,
                            Nutrition = new MealNutritionValues { Calories = 370 } } }
                        : Array.Empty<MealEntryItem>()));
                }
                if (request.RequestUri.AbsolutePath == "/api/cycle/calendar")
                    return Task.FromResult(Json(Array.Empty<CycleCalendarItem>()));
                Assert.That(request.RequestUri.AbsolutePath, Is.EqualTo("/api/workout-sessions/calendar"));
                ++trainingReads;
                return Task.FromResult(Json(trainingReads == 1
                    ? new[] {
                        new WorkoutCalendarEntryItem { WorkoutDate = date, Title = "Upper", Status = WorkoutSessionState.InProgress, CompletedSetCount = 1 },
                        new WorkoutCalendarEntryItem { WorkoutDate = date, Title = "Lower", Status = WorkoutSessionState.Completed, CompletedSetCount = 3 } }
                    : Array.Empty<WorkoutCalendarEntryItem>()));
            });
            await harness.Account.LoginAsync(new LoginRequest());
            var calendar = new FitpleteCalendarDataService(new NutritionCalendarDataService(harness.Meals),
                new WorkoutSessionApiService(harness.Account), new CycleApiService(harness.Account));

            var entries = await calendar.GetEntriesAsync(date, date.AddDays(6));
            Assert.That(entries, Has.Count.EqualTo(3));
            Assert.That(entries.Single(entry => entry.Area == CalendarArea.Nutrition).Calories, Is.EqualTo(370m));
            Assert.That(entries.Where(entry => entry.Area == CalendarArea.Training), Is.EqualTo(new[] {
                new CalendarEntry(date, CalendarArea.Training, "Upper", "1 færdigt sæt · Igangværende"),
                new CalendarEntry(date, CalendarArea.Training, "Lower", "3 færdige sæt · Gennemført") }));

            await harness.Account.LoginAsync(new LoginRequest());
            Assert.That(await calendar.GetEntriesAsync(date, date.AddDays(6)), Is.Empty);
            using var canceled = new CancellationTokenSource();
            canceled.Cancel();
            await Assert.ThrowsAsync<OperationCanceledException>(() => calendar.GetEntriesAsync(date, date, canceled.Token));
            Assert.That(mealReads, Is.EqualTo(2));
            Assert.That(trainingReads, Is.EqualTo(2));
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }

    [TestCase(CalendarArea.Nutrition, "http")]
    [TestCase(CalendarArea.Training, "http")]
    [TestCase(CalendarArea.Cycle, "http")]
    [TestCase(CalendarArea.Cycle, "timeout")]
    [TestCase(CalendarArea.Cycle, "invalid-json")]
    [TestCase(CalendarArea.Cycle, "native-transport")]
    public async Task Calendar_PartialFailure_PreservesOtherAreas_AndRetryReplacesFailure(CalendarArea failedArea, string failure)
    {
        DateOnly date = new(2026, 11, 23);
        bool fail = true;
        var requested = new List<CalendarArea>();
        using var harness = new Harness(request =>
        {
            CalendarArea area = request.RequestUri!.AbsolutePath switch
            {
                "/api/meals" => CalendarArea.Nutrition,
                "/api/workout-sessions/calendar" => CalendarArea.Training,
                "/api/cycle/calendar" => CalendarArea.Cycle,
                _ => throw new AssertionException("Unexpected calendar endpoint")
            };
            requested.Add(area);
            if (fail && area == failedArea)
            {
                if (failure == "timeout") throw new TaskCanceledException("Simulated timeout");
                if (failure == "native-transport") throw new IOException("Simulated native transport failure");
                return Task.FromResult(failure == "invalid-json"
                    ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("invalid JSON") }
                    : new HttpResponseMessage(HttpStatusCode.InternalServerError));
            }
            return Task.FromResult(area switch
            {
                CalendarArea.Nutrition => Json(new[] { new MealEntryItem { Date = date, NameSnapshot = "Havregryn" } }),
                CalendarArea.Training => Json(new[] { new WorkoutCalendarEntryItem { WorkoutDate = date, Title = "Upper", CompletedSetCount = 1 } }),
                _ => Json(new[] { new CycleCalendarItem(date, true, false, CycleSymptomOption.Headache, null) })
            });
        });
        await harness.Account.LoginAsync(new LoginRequest());
        var calendar = new FitpleteCalendarDataService(new NutritionCalendarDataService(harness.Meals),
            new WorkoutSessionApiService(harness.Account), new CycleApiService(harness.Account));
        var partial = await calendar.GetLoadResultAsync(date, date);
        Assert.That(partial.FailedAreas, Is.EqualTo(new[] { failedArea }));
        Assert.That(partial.Entries, Has.Count.EqualTo(2));
        Assert.That(partial.Entries.Any(e => e.Area == failedArea), Is.False);
        Assert.That(requested, Is.EquivalentTo(new[] { CalendarArea.Nutrition, CalendarArea.Training, CalendarArea.Cycle }));
        await Assert.ThrowsAsync<HttpRequestException>(() => calendar.GetEntriesAsync(date, date));

        fail = false;
        var recovered = await calendar.GetLoadResultAsync(date, date);
        Assert.That(recovered.FailedAreas, Is.Empty);
        Assert.That(recovered.Entries, Has.Count.EqualTo(3));
        Assert.That(recovered.Entries.Select(e => e.Area), Is.EquivalentTo(
            new[] { CalendarArea.Nutrition, CalendarArea.Training, CalendarArea.Cycle }));
    }

    [Test]
    public async Task Calendar_CancellationDuringRead_IsNotShownAsAnEmptyOrFailedArea()
    {
        using var cancellation = new CancellationTokenSource();
        int reads = 0;
        using var harness = new Harness(request =>
        {
            reads++;
            cancellation.Cancel();
            throw new OperationCanceledException(cancellation.Token);
        });
        await harness.Account.LoginAsync(new LoginRequest());
        var calendar = new FitpleteCalendarDataService(new NutritionCalendarDataService(harness.Meals),
            new WorkoutSessionApiService(harness.Account), new CycleApiService(harness.Account));
        DateOnly date = new(2026, 11, 23);
        await Assert.ThrowsAsync<OperationCanceledException>(() => calendar.GetLoadResultAsync(date, date, cancellation.Token));
        Assert.That(reads, Is.EqualTo(1));
    }

    private static HttpResponseMessage Session() => Json(new LoginSessionResponse
    {
        User = new UserProfile { Id = Guid.NewGuid(), UserName = "TestUser" },
        AccessToken = "access-one", RefreshToken = "refresh-one"
    });

    private sealed class Harness : IDisposable
    {
        private readonly HttpClient _http;
        public AccountApiService Account { get; }
        public MealApiService Meals { get; }
        public Harness(Func<HttpRequestMessage, Task<HttpResponseMessage>> send)
        {
            _http = new HttpClient(new Handler(request => request.RequestUri!.AbsolutePath == "/api/account/login"
                ? Task.FromResult(Session()) : send(request))) { BaseAddress = new Uri("https://localhost:7095/") };
            Account = new AccountApiService(_http, new MemoryStorage(), TimeProvider.System);
            Meals = new MealApiService(Account);
        }
        public void Dispose() => _http.Dispose();
    }
    private sealed class Handler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request);
    }
    private sealed class MemoryStorage : ISecureStorage
    {
        private readonly Dictionary<string, string> _values = [];
        public Task<string?> GetAsync(string key) => Task.FromResult(_values.GetValueOrDefault(key));
        public Task SetAsync(string key, string value) { _values[key] = value; return Task.CompletedTask; }
        public bool Remove(string key) => _values.Remove(key);
        public void RemoveAll() => _values.Clear();
    }
}

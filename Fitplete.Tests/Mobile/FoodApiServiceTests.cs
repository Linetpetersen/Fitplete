using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Fitplete.Mobile.Models;
using Fitplete.Mobile.Services;
using Microsoft.Maui.Storage;

namespace Fitplete.Tests.Mobile;

[TestFixture]
public sealed class FoodApiServiceTests
{
    private static readonly Guid FoodId = Guid.Parse("c65d3686-f349-49c5-a382-888a904d4778");

    [Test]
    public async Task Search_EncodesTerm_AndUsesExistingAccountToken()
    {
        using var harness = new Harness(request =>
        {
            Assert.That(request.Headers.Authorization!.Parameter, Is.EqualTo("access-one"));
            Assert.That(request.RequestUri!.Query, Is.EqualTo("?search=%C3%86ble%20%26%20havre%2F%2B"));
            return Task.FromResult(Json(new[] { new FoodItem { Id = FoodId, Name = "Oats" } }));
        });
        await harness.LoginAsync();

        var result = await harness.Foods.SearchAsync("  Æble & havre/+  ");

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].Id, Is.EqualTo(FoodId));
    }

    [TestCase("en-US")]
    [TestCase("da-DK")]
    public async Task Calculate_UsesDecimalPointRegardlessOfDeviceCulture(string culture)
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            using var harness = new Harness(request =>
            {
                Assert.That(request.RequestUri!.Query, Is.EqualTo("?grams=150.5"));
                return Task.FromResult(Json(new NutritionResult { Calories = 556.85m }));
            });
            await harness.LoginAsync();

            NutritionResult result = await harness.Foods.CalculateAsync(FoodId, 150.5m);

            Assert.That(result.Calories, Is.EqualTo(556.85m));
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }

    [TestCase("en-US")]
    [TestCase("da-DK")]
    public void FoodForm_EnforcesSqlDecimalLimitRegardlessOfCulture(string culture)
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            var form = new FoodForm { Name = "Oats", CaloriesPer100g = 999999.999m };
            var errors = new List<ValidationResult>();
            Assert.That(Validator.TryValidateObject(form, new ValidationContext(form), errors, true), Is.True);

            form.CaloriesPer100g = 1000000m;
            errors.Clear();

            Assert.That(Validator.TryValidateObject(form, new ValidationContext(form), errors, true), Is.False);
            Assert.That(errors.Any(error => error.MemberNames.Contains(nameof(FoodForm.CaloriesPer100g))), Is.True);
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }

    [Test]
    public async Task FoodRequest_WithRejectedAccessToken_UsesAccountRotationAndRetries()
    {
        int foodRequests = 0;
        int refreshRequests = 0;
        using var harness = new Harness(request =>
        {
            if (request.RequestUri!.AbsolutePath == "/api/account/refresh")
            {
                refreshRequests++;
                return Task.FromResult(Session("renewed"));
            }
            foodRequests++;
            if (foodRequests == 1)
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));

            Assert.That(request.Headers.Authorization!.Parameter, Is.EqualTo("access-renewed"));
            return Task.FromResult(Json(new FoodItem { Id = FoodId, Name = "Oats" }));
        });
        await harness.LoginAsync();

        FoodItem result = await harness.Foods.GetByIdAsync(FoodId);

        Assert.That(result.Id, Is.EqualTo(FoodId));
        Assert.That(refreshRequests, Is.EqualTo(1));
        Assert.That(foodRequests, Is.EqualTo(2));
    }

    [Test]
    public async Task Delete_AcceptsNoContentWithoutTryingToReadJson()
    {
        using var harness = new Harness(request =>
        {
            Assert.That(request.Method, Is.EqualTo(HttpMethod.Delete));
            Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo($"/api/foods/{FoodId}"));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
        });
        await harness.LoginAsync();

        await harness.Foods.DeleteAsync(FoodId);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase(" h ")]
    public async Task Search_ShortTerm_DoesNotMakeHttpRequest(string? term)
    {
        using var harness = new Harness(_ => throw new AssertionException("Catalog request must not be sent."));
        await harness.LoginAsync();

        Assert.That(await harness.Foods.SearchAsync(term), Is.Empty);
    }

    private static HttpResponseMessage Json<T>(T value) => new(HttpStatusCode.OK) { Content = JsonContent.Create(value) };
    private static HttpResponseMessage Session(string version) => Json(new LoginSessionResponse
    {
        User = new UserProfile { Id = Guid.Parse("016f9fa2-b05d-4fa5-942e-39523ad39ed6"), UserName = "TestUser" },
        AccessToken = $"access-{version}", RefreshToken = $"refresh-{version}"
    });

    private sealed class Harness : IDisposable
    {
        private readonly HttpClient _http;
        private readonly AccountApiService _account;
        public FoodApiService Foods { get; }

        public Harness(Func<HttpRequestMessage, Task<HttpResponseMessage>> send)
        {
            _http = new HttpClient(new Handler(request => request.RequestUri!.AbsolutePath == "/api/account/login"
                ? Task.FromResult(Session("one")) : send(request))) { BaseAddress = new Uri("https://localhost:7095/") };
            _account = new AccountApiService(_http, new MemoryStorage(), TimeProvider.System);
            Foods = new FoodApiService(_account);
        }

        public Task LoginAsync() => _account.LoginAsync(new LoginRequest());
        public void Dispose() => _http.Dispose();
    }

    private sealed class Handler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request);
    }

    private sealed class MemoryStorage : ISecureStorage
    {
        private readonly Dictionary<string, string> _values = new();
        public Task<string?> GetAsync(string key) => Task.FromResult(_values.GetValueOrDefault(key));
        public Task SetAsync(string key, string value) { _values[key] = value; return Task.CompletedTask; }
        public bool Remove(string key) => _values.Remove(key);
        public void RemoveAll() => _values.Clear();
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Fitplete.Mobile.Models;
using Fitplete.Mobile.Services;
using Microsoft.Maui.Storage;

namespace Fitplete.Tests.Mobile;

[TestFixture]
public sealed class RecipeApiServiceTests
{
    [Test]
    public async Task UpdateComplete_Conflict_IsReportedWithoutRetryingStaleRequest()
    {
        int requests = 0;
        using var harness = new Harness(_ =>
        {
            requests++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Conflict)
            {
                Content = JsonContent.Create(new { detail = "Opskriften er ændret et andet sted." })
            });
        });
        await harness.Account.LoginAsync(new LoginRequest());
        var error = await Assert.ThrowsAsync<ApiRequestException>(() => harness.Recipes.UpdateCompleteAsync(
            Guid.NewGuid(), new("Opskrift", 1, [new(Guid.NewGuid(), 100m)], 1)));
        Assert.That(error!.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(requests, Is.EqualTo(1));
    }

    [Test]
    public async Task UpdateComplete_SendsFullRecipeInOnePutRequest()
    {
        Guid id = Guid.NewGuid();
        Guid foodId = Guid.NewGuid();
        using var harness = new Harness(async request =>
        {
            Assert.That(request.Method, Is.EqualTo(HttpMethod.Put));
            Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo($"/api/recipes/{id}"));
            using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
            Assert.That(body.RootElement.GetProperty("revision").GetInt32(), Is.EqualTo(7));
            Assert.That(body.RootElement.GetProperty("portions").GetInt32(), Is.EqualTo(3));
            Assert.That(body.RootElement.GetProperty("ingredients")[0].GetProperty("grams").GetDecimal(), Is.EqualTo(125.5m));
            return Json(new RecipeItem { Id = id, Portions = 3 });
        });
        await harness.Account.LoginAsync(new LoginRequest());
        RecipeItem result = await harness.Recipes.UpdateCompleteAsync(id,
            new CompleteRecipeRequest("Rice", 3, [new CompleteRecipeIngredientRequest(foodId, 125.5m)], 7));
        Assert.That(result.Portions, Is.EqualTo(3));
    }

    [Test]
    public async Task DeleteRecipe_UsesAuthenticatedDelete()
    {
        Guid id = Guid.NewGuid();
        using var harness = new Harness(request =>
        {
            Assert.That(request.Method, Is.EqualTo(HttpMethod.Delete));
            Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo($"/api/recipes/{id}"));
            Assert.That(request.RequestUri.Query, Is.EqualTo("?revision=7"));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
        });
        await harness.Account.LoginAsync(new LoginRequest());
        await harness.Recipes.DeleteAsync(id, 7);
    }

    [Test]
    public async Task CreateComplete_SendsSingleRequestWithAllIngredients()
    {
        Guid foodId = Guid.NewGuid();
        int requests = 0;
        using var harness = new Harness(async request =>
        {
            requests++;
            Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/api/recipes"));
            Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
            using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
            Assert.That(body.RootElement.GetProperty("name").GetString(), Is.EqualTo("Oatmeal"));
            Assert.That(body.RootElement.GetProperty("ingredients")[0].GetProperty("foodId").GetGuid(), Is.EqualTo(foodId));
            return Json(new RecipeItem { Name = "Oatmeal" });
        });
        await harness.Account.LoginAsync(new LoginRequest());
        RecipeItem result = await harness.Recipes.CreateCompleteAsync(new CompleteRecipeRequest(
            "Oatmeal", 2, [new CompleteRecipeIngredientRequest(foodId, 100m)]));
        Assert.That(result.Name, Is.EqualTo("Oatmeal"));
        Assert.That(requests, Is.EqualTo(1));
    }

    [Test]
    public async Task Search_RejectedToken_RotatesThroughAccountAndRetriesEncodedSearch()
    {
        int requests = 0;
        int refreshes = 0;
        using var harness = new Harness(request =>
        {
            if (request.RequestUri!.AbsolutePath == "/api/account/refresh")
            {
                refreshes++;
                return Task.FromResult(Session("renewed"));
            }

            requests++;
            Assert.That(request.RequestUri.Query, Is.EqualTo("?search=%C3%86ble%20%26%20havre%2F%2B"));
            if (requests == 1) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));
            Assert.That(request.Headers.Authorization!.Parameter, Is.EqualTo("access-renewed"));
            return Task.FromResult(Json(Array.Empty<RecipeItem>()));
        });
        await harness.Account.LoginAsync(new LoginRequest());

        var result = await harness.Recipes.SearchAsync("  Æble & havre/+  ");

        Assert.That(result, Is.Empty);
        Assert.That(requests, Is.EqualTo(2));
        Assert.That(refreshes, Is.EqualTo(1));
    }

    [TestCase(null)]
    [TestCase("   ")]
    [TestCase(" a ")]
    public async Task Search_ShortInput_SendsNoRequest(string? term)
    {
        using var harness = new Harness(_ => throw new AssertionException("No catalog request expected."));
        Assert.That(await harness.Recipes.SearchAsync(term), Is.Empty);
    }

    private static HttpResponseMessage Json<T>(T value) => new(HttpStatusCode.OK) { Content = JsonContent.Create(value) };
    private static HttpResponseMessage Session(string version) => Json(new LoginSessionResponse
    {
        User = new UserProfile { Id = Guid.NewGuid(), UserName = "TestUser" },
        AccessToken = $"access-{version}", RefreshToken = $"refresh-{version}"
    });

    private sealed class Harness : IDisposable
    {
        private readonly HttpClient _http;
        public AccountApiService Account { get; }
        public RecipeApiService Recipes { get; }

        public Harness(Func<HttpRequestMessage, Task<HttpResponseMessage>> send)
        {
            _http = new HttpClient(new Handler(request => request.RequestUri!.AbsolutePath == "/api/account/login"
                ? Task.FromResult(Session("one")) : send(request))) { BaseAddress = new Uri("https://localhost:7095/") };
            Account = new AccountApiService(_http, new MemoryStorage(), TimeProvider.System);
            Recipes = new RecipeApiService(Account);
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

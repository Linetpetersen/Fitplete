using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http.Json;
using Fitplete.Mobile.Models;
using Fitplete.Mobile.Services;
using Microsoft.Maui.Storage;

namespace Fitplete.Tests.Mobile;

[TestFixture]
public sealed class AccountApiServiceTests
{
    private const string TokenKey = "fitplete.refresh_token";
    private static readonly Guid UserId = Guid.Parse("7e336e8a-f01b-43ee-8550-f4f1ef80f901");

    [Test]
    public async Task LockedLogin_PreservesServerWaitTime_WithoutCreatingASession()
    {
        var storage = new MemoryStorage();
        using var http = Client(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests)
            { Content = JsonContent.Create(new ApiProblem { Detail = "Login er midlertidigt låst." }) };
            response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromMinutes(15));
            return Task.FromResult(response);
        });
        var service = new AccountApiService(http, storage, TimeProvider.System);
        var error = await Assert.ThrowsAsync<ApiRequestException>(() => service.LoginAsync(new LoginRequest()));
        Assert.That(error!.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
        Assert.That(error.RetryAfter, Is.EqualTo(TimeSpan.FromMinutes(15)));
        Assert.That(error.Message, Is.EqualTo("Login er midlertidigt låst."));
        Assert.That(service.CurrentUser, Is.Null);
        Assert.That(storage.Values, Is.Empty);
    }

    [Test]
    public async Task Login_StoresOnlyRefreshToken_AndAuthenticatesUser()
    {
        var storage = new MemoryStorage();
        using var http = Client(_ => Task.FromResult(Session("one")));
        var service = new AccountApiService(http, storage, TimeProvider.System);
        using var provider = new MobileAuthenticationStateProvider(service);

        await service.LoginAsync(new LoginRequest { Email = "test@example.com", Password = "ExamplePassword123!" });

        Assert.That(storage.Values, Has.Count.EqualTo(1));
        Assert.That(storage.Values[TokenKey], Is.EqualTo("refresh-one"));
        Assert.That((await provider.GetAuthenticationStateAsync()).User.Identity!.IsAuthenticated, Is.True);
    }

    [Test]
    public async Task Restore_UsesSavedRefreshToken_AndStoresRotatedToken()
    {
        var storage = new MemoryStorage(); storage.Values[TokenKey] = "saved-token";
        using var http = Client(async request =>
        {
            Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/api/account/refresh"));
            Assert.That((await request.Content!.ReadFromJsonAsync<RefreshTokenRequest>())!.RefreshToken, Is.EqualTo("saved-token"));
            return Session("restored");
        });
        var service = new AccountApiService(http, storage, TimeProvider.System);

        await service.RestoreAsync();

        Assert.That(service.CurrentUser!.Id, Is.EqualTo(UserId));
        Assert.That(storage.Values[TokenKey], Is.EqualTo("refresh-restored"));
    }

    [Test]
    public async Task Restore_WhenOffline_KeepsSavedSessionForRetry()
    {
        var storage = new MemoryStorage(); storage.Values[TokenKey] = "saved-token";
        bool offline = true;
        using var http = Client(_ => offline ? throw new HttpRequestException("Offline") : Task.FromResult(Session("online")));
        var service = new AccountApiService(http, storage, TimeProvider.System);

        await Assert.ThrowsAsync<HttpRequestException>(() => service.RestoreAsync());
        Assert.That(storage.Values[TokenKey], Is.EqualTo("saved-token"));
        offline = false;
        await service.RestoreAsync();
        Assert.That(service.CurrentUser, Is.Not.Null);
    }

    [Test]
    public async Task Restore_WhenTokenIsRevoked_ClearsSavedSession()
    {
        var storage = new MemoryStorage(); storage.Values[TokenKey] = "revoked-token";
        using var http = Client(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized)));
        var service = new AccountApiService(http, storage, TimeProvider.System);

        await service.RestoreAsync();

        Assert.That(service.CurrentUser, Is.Null);
        Assert.That(storage.Values, Is.Empty);
    }

    [Test]
    public async Task ExpiredAccessToken_ConcurrentRequests_RotateOnce()
    {
        var clock = new TestClock();
        var storage = new MemoryStorage();
        int rotations = 0;
        using var http = Client(async request =>
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/login")) return Session("initial");
            if (request.RequestUri.AbsolutePath.EndsWith("/refresh"))
            {
                Interlocked.Increment(ref rotations);
                await Task.Delay(30);
                return Session("renewed");
            }
            Assert.That(request.Headers.Authorization!.Parameter, Is.EqualTo("access-renewed"));
            return Json(Profile());
        });
        var service = new AccountApiService(http, storage, clock);
        await service.LoginAsync(new LoginRequest());
        clock.Now += TimeSpan.FromMinutes(15);

        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => service.GetProfileAsync()));

        Assert.That(rotations, Is.EqualTo(1));
        Assert.That(storage.Values[TokenKey], Is.EqualTo("refresh-renewed"));
    }

    [Test]
    public async Task ServerRejectsAccessToken_RotatesAndRetriesOnce()
    {
        var storage = new MemoryStorage();
        int rotations = 0; int profiles = 0;
        using var http = Client(request =>
        {
            string path = request.RequestUri!.AbsolutePath;
            if (path.EndsWith("/login")) return Task.FromResult(Session("initial"));
            if (path.EndsWith("/refresh")) { rotations++; return Task.FromResult(Session("renewed")); }
            profiles++;
            return Task.FromResult(profiles == 1 ? new HttpResponseMessage(HttpStatusCode.Unauthorized) : Json(Profile()));
        });
        var service = new AccountApiService(http, storage, TimeProvider.System);
        await service.LoginAsync(new LoginRequest());

        await service.GetProfileAsync();

        Assert.That(rotations, Is.EqualTo(1));
        Assert.That(profiles, Is.EqualTo(2));
    }

    [Test]
    public async Task Logout_WhenOffline_RemovesLocalSessionAndReportsUnconfirmedRevocation()
    {
        var storage = new MemoryStorage();
        using var http = Client(request => request.RequestUri!.AbsolutePath.EndsWith("/login")
            ? Task.FromResult(Session("initial")) : throw new HttpRequestException("Offline"));
        var service = new AccountApiService(http, storage, TimeProvider.System);
        await service.LoginAsync(new LoginRequest());

        bool revoked = await service.LogoutAsync();

        Assert.That(revoked, Is.False);
        Assert.That(service.CurrentUser, Is.Null);
        Assert.That(storage.Values, Is.Empty);
    }

    [Test]
    public async Task Logout_DuringRefresh_CannotRestoreLoggedOutSession()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var storage = new MemoryStorage(); storage.Values[TokenKey] = "saved-token";
        string? revokedToken = null;
        using var http = Client(async request =>
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/refresh"))
            {
                started.SetResult();
                await release.Task.WaitAsync(TimeSpan.FromSeconds(5));
                return Session("rotated");
            }
            revokedToken = (await request.Content!.ReadFromJsonAsync<RefreshTokenRequest>())!.RefreshToken;
            return new HttpResponseMessage(HttpStatusCode.NoContent);
        });
        var service = new AccountApiService(http, storage, TimeProvider.System);
        Task restore = service.RestoreAsync();
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Task<bool> logout = service.LogoutAsync();
        release.SetResult();
        await Task.WhenAll(restore, logout);

        Assert.That(revokedToken, Is.EqualTo("refresh-rotated"));
        Assert.That(service.CurrentUser, Is.Null);
        Assert.That(storage.Values, Is.Empty);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task SuccessfulPasswordChangeOrDeletion_ClearsSession(bool delete)
    {
        var storage = new MemoryStorage();
        using var http = Client(request => Task.FromResult(request.RequestUri!.AbsolutePath.EndsWith("/login")
            ? Session("initial") : new HttpResponseMessage(HttpStatusCode.NoContent)));
        var service = new AccountApiService(http, storage, TimeProvider.System);
        await service.LoginAsync(new LoginRequest());

        if (delete) await service.DeleteAccountAsync();
        else await service.ChangePasswordAsync(new ChangePasswordRequest());

        Assert.That(storage.Values, Is.Empty);
        Assert.That(service.CurrentUser, Is.Null);
    }

    [Test]
    public void Registration_RejectsPasswordsShorterThanBackendMinimum()
    {
        var request = new RegisterRequest { UserName = "TestUser", Email = "test@example.com", Password = "Eight123" };
        var errors = new List<ValidationResult>();

        bool valid = Validator.TryValidateObject(request, new ValidationContext(request), errors, true);

        Assert.That(valid, Is.False);
        Assert.That(errors.Any(error => error.MemberNames.Contains(nameof(RegisterRequest.Password))), Is.True);
    }

    private static UserProfile Profile() => new() { Id = UserId, UserName = "TestUser", Email = "test@example.com", BirthDate = new DateOnly(2000, 1, 1) };
    private static HttpResponseMessage Session(string version) => Json(new LoginSessionResponse { User = Profile(), AccessToken = $"access-{version}", RefreshToken = $"refresh-{version}" });
    private static HttpResponseMessage Json<T>(T value) => new(HttpStatusCode.OK) { Content = JsonContent.Create(value) };
    private static HttpClient Client(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) => new(new Handler(send)) { BaseAddress = new Uri("https://localhost:7095/") };

    private sealed class Handler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request);
    }

    private sealed class MemoryStorage : ISecureStorage
    {
        public Dictionary<string, string> Values { get; } = new();
        public Task<string?> GetAsync(string key) => Task.FromResult(Values.GetValueOrDefault(key));
        public Task SetAsync(string key, string value) { Values[key] = value; return Task.CompletedTask; }
        public bool Remove(string key) => Values.Remove(key);
        public void RemoveAll() => Values.Clear();
    }

    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 11, 8, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }
}

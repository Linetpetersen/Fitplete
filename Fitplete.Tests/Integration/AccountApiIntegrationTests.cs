using System.Net;
using Fitplete.Application.Account.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Fitplete.Tests.Integration;

[TestFixture]
public sealed class AccountApiIntegrationTests : SqlApiTestBase
{
    [Test]
    public async Task ConcurrentRefreshes_CreateExactlyOneReplacementSession()
    {
        var account = await RegisterAsync();
        var request = new RefreshTokenRequest(account.RefreshToken);

        var attempts = await Task.WhenAll(
            SendAsync(HttpMethod.Post, "/api/account/refresh", request),
            SendAsync(HttpMethod.Post, "/api/account/refresh", request));
        using var first = attempts[0];
        using var second = attempts[1];

        Assert.That(attempts.Select(response => response.StatusCode),
            Is.EquivalentTo(new[] { HttpStatusCode.OK, HttpStatusCode.Unauthorized }));
        var replacement = await ReadAsync<LoginSessionResponse>(attempts.Single(response => response.IsSuccessStatusCode));
        Assert.That(replacement.RefreshToken, Is.Not.EqualTo(account.RefreshToken));
        Assert.That(replacement.User.Id, Is.EqualTo(account.Id));

        await using var database = OpenDatabase();
        var sessions = await database.RefreshSessions.AsNoTracking().Where(session => session.UserId == account.Id).ToListAsync();
        Assert.That(sessions, Has.Count.EqualTo(2));
        Assert.That(sessions.Count(session => session.RevokedAtUtc is null), Is.EqualTo(1));

        using var refresh = await SendAsync(HttpMethod.Post, "/api/account/refresh", new RefreshTokenRequest(replacement.RefreshToken));
        Assert.That(refresh.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Logout_StopsThatSessionFromRefreshing()
    {
        var account = await RegisterAsync();
        using var secondLogin = await SendAsync(HttpMethod.Post, "/api/account/login", new LoginUserRequest(account.Email, Password));
        var independentSession = await ReadAsync<LoginSessionResponse>(secondLogin);

        var request = new RefreshTokenRequest(account.RefreshToken);
        using var logout = await SendAsync(HttpMethod.Post, "/api/account/logout", request);
        Assert.That(logout.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        using var rejectedRefresh = await SendAsync(HttpMethod.Post, "/api/account/refresh", request);
        using var otherRefresh = await SendAsync(HttpMethod.Post, "/api/account/refresh", new RefreshTokenRequest(independentSession.RefreshToken));
        Assert.That(rejectedRefresh.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(otherRefresh.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task PasswordChange_RevokesAllExistingRefreshSessions()
    {
        var account = await RegisterAsync();
        using var secondLogin = await SendAsync(HttpMethod.Post, "/api/account/login", new LoginUserRequest(account.Email, Password));
        var secondSession = await ReadAsync<LoginSessionResponse>(secondLogin);
        const string newPassword = "FitpleteChanged456!";

        using var changed = await SendAsync(HttpMethod.Put, "/api/account/password",
            new ChangePasswordRequest(Password, newPassword), account.AccessToken);
        Assert.That(changed.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        foreach (string token in new[] { account.RefreshToken, secondSession.RefreshToken })
        {
            using var refresh = await SendAsync(HttpMethod.Post, "/api/account/refresh", new RefreshTokenRequest(token));
            Assert.That(refresh.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        }

        using var oldLogin = await SendAsync(HttpMethod.Post, "/api/account/login", new LoginUserRequest(account.Email, Password));
        using var newLogin = await SendAsync(HttpMethod.Post, "/api/account/login", new LoginUserRequest(account.Email, newPassword));
        Assert.That(oldLogin.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(newLogin.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [TestCase("/api/account/me")]
    [TestCase("/api/meals/day?date=2026-01-15")]
    [TestCase("/api/workout-sessions/profile")]
    [TestCase("/api/cycle?date=2026-01-15")]
    public async Task PrivateEndpoint_RejectsMissingAndExpiredCredentials(string path)
    {
        var account = await RegisterAsync();
        using var authenticated = await SendAsync(HttpMethod.Get, path, accessToken: account.AccessToken);
        using var anonymous = await SendAsync(HttpMethod.Get, path);
        using var expired = await SendAsync(HttpMethod.Get, path, accessToken: CreateExpiredAccessToken(account.Id));

        Assert.That(authenticated.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(anonymous.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(expired.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task FifthWrongPassword_ReturnsRetryAfterAndBlocksTheCorrectPassword()
    {
        var account = await RegisterAsync();
        var wrong = new LoginUserRequest(account.Email, "FitpleteIncorrect123!");

        for (int attempt = 1; attempt < 5; attempt++)
        {
            using var failure = await SendAsync(HttpMethod.Post, "/api/account/login", wrong);
            Assert.That(failure.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), $"Wrong password attempt {attempt}");
            Assert.That(failure.Headers.RetryAfter, Is.Null);
        }

        using var locked = await SendAsync(HttpMethod.Post, "/api/account/login", wrong);
        Assert.That(locked.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
        Assert.That(locked.Headers.RetryAfter?.Delta,
            Is.InRange(TimeSpan.FromMinutes(14), TimeSpan.FromMinutes(15)));

        using var duringLock = await SendAsync(HttpMethod.Post, "/api/account/login", new LoginUserRequest(account.Email, Password));
        Assert.That(duringLock.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
        Assert.That(duringLock.Headers.RetryAfter?.Delta,
            Is.InRange(TimeSpan.FromMinutes(14), locked.Headers.RetryAfter!.Delta!.Value));

        await using var database = OpenDatabase();
        Assert.That(await database.RefreshSessions.CountAsync(session => session.UserId == account.Id), Is.EqualTo(1));
    }
}

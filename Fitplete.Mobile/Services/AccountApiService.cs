using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Fitplete.Mobile.Models;
using Microsoft.Maui.Storage;

namespace Fitplete.Mobile.Services;

public sealed class AccountApiService
{
    private const string RefreshTokenKey = "fitplete.refresh_token";
    private readonly HttpClient _http;
    private readonly ISecureStorage _storage;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _refreshGate = new(1, 1);
    private string? _accessToken;
    private DateTimeOffset _accessExpiresAtUtc;

    public UserProfile? CurrentUser { get; private set; }
    public event Action? StateChanged;

    public AccountApiService(HttpClient http, ISecureStorage storage, TimeProvider timeProvider)
    {
        _http = http;
        _storage = storage;
        _timeProvider = timeProvider;
    }

    public async Task<UserProfile> RegisterAsync(RegisterRequest request)
    {
        using HttpResponseMessage response = await _http.PostAsJsonAsync(
            "api/account/register", request);

        await EnsureSuccessAsync(response);
        return await ReadRequiredAsync<UserProfile>(response);
    }

    public async Task LoginAsync(LoginRequest request)
    {
        await _refreshGate.WaitAsync();
        try
        {
            using HttpResponseMessage response = await _http.PostAsJsonAsync(
                "api/account/login", request);

            await EnsureSuccessAsync(response);
            LoginSessionResponse session =
                await ReadRequiredAsync<LoginSessionResponse>(response);

            await StoreSessionAsync(session);
        }
        finally
        {
            _refreshGate.Release();
        }
    }

    public async Task RestoreAsync()
    {
        if (CurrentUser is not null)
        {
            return;
        }

        try
        {
            await GetAccessTokenAsync();
        }
        catch (ApiRequestException exception)
            when (exception.StatusCode == HttpStatusCode.Unauthorized)
        {
            return;
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            await ClearLocalSessionAsync();
        }
    }

    public async Task<UserProfile> GetProfileAsync()
    {
        using HttpResponseMessage response = await SendAuthorizedAsync(
            HttpMethod.Get, "api/account/me");

        await EnsureSuccessAsync(response);
        UserProfile user = await ReadRequiredAsync<UserProfile>(response);
        CurrentUser = user;
        StateChanged?.Invoke();
        return user;
    }

    public async Task<UserProfile> UpdateProfileAsync(
        UpdateProfileRequest request)
    {
        using HttpResponseMessage response = await SendAuthorizedAsync(
            HttpMethod.Put, "api/account/me", request);

        await EnsureSuccessAsync(response);
        UserProfile user = await ReadRequiredAsync<UserProfile>(response);
        CurrentUser = user;
        StateChanged?.Invoke();
        return user;
    }

    public async Task ChangePasswordAsync(ChangePasswordRequest request)
    {
        using HttpResponseMessage response = await SendAuthorizedAsync(
            HttpMethod.Put, "api/account/password", request);

        await EnsureSuccessAsync(response);
        await ClearLocalSessionAsync();
    }

    public async Task DeleteAccountAsync()
    {
        using HttpResponseMessage response = await SendAuthorizedAsync(
            HttpMethod.Delete, "api/account/me");

        await EnsureSuccessAsync(response);
        await ClearLocalSessionAsync();
    }

    public async Task<bool> LogoutAsync()
    {
        await _refreshGate.WaitAsync();
        bool revokedOnServer = true;

        try
        {
            string? refreshToken = await _storage.GetAsync(
                RefreshTokenKey);

            if (!string.IsNullOrWhiteSpace(refreshToken))
            {
                using HttpResponseMessage response =
                    await _http.PostAsJsonAsync(
                        "api/account/logout",
                        new RefreshTokenRequest
                        {
                            RefreshToken = refreshToken
                        });

                revokedOnServer = response.IsSuccessStatusCode;
            }
        }
        catch (HttpRequestException)
        {
            revokedOnServer = false;
        }
        catch (TaskCanceledException)
        {
            revokedOnServer = false;
        }
        finally
        {
            try
            {
                ForgetLocalSession();
            }
            finally
            {
                _refreshGate.Release();
            }
        }

        return revokedOnServer;
    }

    internal async Task<T> SendAuthorizedJsonAsync<T>(
        HttpMethod method,
        string url,
        object? body = null)
    {
        using HttpResponseMessage response =
            await SendAuthorizedAsync(method, url, body);

        await EnsureSuccessAsync(response);
        return await ReadRequiredAsync<T>(response);
    }

    internal async Task SendAuthorizedNoContentAsync(
        HttpMethod method,
        string url)
    {
        using HttpResponseMessage response =
            await SendAuthorizedAsync(method, url);

        await EnsureSuccessAsync(response);
    }

    private async Task<HttpResponseMessage> SendAuthorizedAsync(
        HttpMethod method,
        string url,
        object? body = null)
    {
        string token = await GetAccessTokenAsync();

        using HttpRequestMessage request = CreateAuthorizedRequest(
            method, url, token, body);

        HttpResponseMessage response = await _http.SendAsync(request);

        if (response.StatusCode != HttpStatusCode.Unauthorized)
        {
            return response;
        }

        response.Dispose();

        string renewedToken = await GetAccessTokenAsync(token);

        using HttpRequestMessage retry = CreateAuthorizedRequest(
            method, url, renewedToken, body);

        return await _http.SendAsync(retry);
    }

    private static HttpRequestMessage CreateAuthorizedRequest(
        HttpMethod method,
        string url,
        string token,
        object? body)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return request;
    }

    private async Task<string> GetAccessTokenAsync(
        string? rejectedToken = null)
    {
        await _refreshGate.WaitAsync();

        try
        {
            if (rejectedToken is not null &&
                _accessToken is not null &&
                _accessToken != rejectedToken)
            {
                return _accessToken;
            }

            if (rejectedToken is null &&
                _accessToken is not null &&
                _timeProvider.GetUtcNow() < _accessExpiresAtUtc)
            {
                return _accessToken;
            }

            string? refreshToken = await _storage.GetAsync(
                RefreshTokenKey);

            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                throw new ApiRequestException(
                    HttpStatusCode.Unauthorized,
                    "Du skal logge ind.");
            }

            using HttpResponseMessage response = await _http.PostAsJsonAsync(
                "api/account/refresh",
                new RefreshTokenRequest
                {
                    RefreshToken = refreshToken
                });

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                ForgetLocalSession();
                throw new ApiRequestException(
                    HttpStatusCode.Unauthorized,
                    "Din session er udløbet. Log ind igen.");
            }

            await EnsureSuccessAsync(response);
            LoginSessionResponse session =
                await ReadRequiredAsync<LoginSessionResponse>(response);

            await StoreSessionAsync(session);
            return _accessToken!;
        }
        finally
        {
            _refreshGate.Release();
        }
    }

    private async Task StoreSessionAsync(LoginSessionResponse session)
    {
        if (session.User.Id == Guid.Empty ||
            string.IsNullOrWhiteSpace(session.AccessToken) ||
            string.IsNullOrWhiteSpace(session.RefreshToken))
        {
            throw new InvalidOperationException(
                "API'et returnerede et ugyldigt login-svar.");
        }

        await _storage.SetAsync(
            RefreshTokenKey, session.RefreshToken);

        _accessToken = session.AccessToken;
        _accessExpiresAtUtc = _timeProvider.GetUtcNow().AddMinutes(14);
        CurrentUser = session.User;
        StateChanged?.Invoke();
    }

    private async Task ClearLocalSessionAsync()
    {
        await _refreshGate.WaitAsync();
        try
        {
            ForgetLocalSession();
        }
        finally
        {
            _refreshGate.Release();
        }
    }

    private void ForgetLocalSession()
    {
        try
        {
            _storage.Remove(RefreshTokenKey);
        }
        finally
        {
            _accessToken = null;
            _accessExpiresAtUtc = default;
            CurrentUser = null;
            StateChanged?.Invoke();
        }
    }

    private static async Task<T> ReadRequiredAsync<T>(
        HttpResponseMessage response)
    {
        T? value = await response.Content.ReadFromJsonAsync<T>();

        if (value is null)
        {
            throw new InvalidOperationException(
                "API'et returnerede et tomt svar.");
        }

        return value;
    }

    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        string message = response.StatusCode switch
        {
            HttpStatusCode.BadRequest => "Kontrollér de indtastede oplysninger.",
            HttpStatusCode.Unauthorized => "Forkert login eller udløbet session.",
            HttpStatusCode.Conflict => "Oplysningerne er allerede i brug.",
            HttpStatusCode.NotFound => "Brugeren blev ikke fundet.",
            HttpStatusCode.TooManyRequests => "For mange loginforsøg. Prøv igen senere.",
            _ => $"Serveren returnerede HTTP {(int)response.StatusCode}."
        };

        try
        {
            ApiProblem? problem =
                await response.Content.ReadFromJsonAsync<ApiProblem>();

            if (!string.IsNullOrWhiteSpace(problem?.Detail))
            {
                message = problem.Detail;
            }
            else if (problem?.Errors is { Count: > 0 })
            {
                message = string.Join(" ", problem.Errors.Values.SelectMany(x => x));
            }
        }
        catch (JsonException)
        {
        }
        catch (NotSupportedException)
        {
        }

        TimeSpan? retryAfter = response.Headers.RetryAfter?.Delta;
        if (retryAfter is null && response.Headers.RetryAfter?.Date is { } retryAt)
            retryAfter = retryAt - DateTimeOffset.UtcNow;
        throw new ApiRequestException(response.StatusCode, message, retryAfter);
    }
}

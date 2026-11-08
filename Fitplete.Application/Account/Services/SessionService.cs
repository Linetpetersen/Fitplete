using Fitplete.Application.Account.DTOs;
using Fitplete.Application.Account.Interfaces;
using Fitplete.Domain.Account;

namespace Fitplete.Application.Account.Services;

public sealed class SessionService
{
    private readonly AccountService _accountService;
    private readonly ITokenService _tokenService;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IRefreshSessionRepository _sessions;

    public SessionService(
        AccountService accountService,
        ITokenService tokenService,
        IRefreshTokenService refreshTokenService,
        IRefreshSessionRepository sessions)
    {
        _accountService = accountService;
        _tokenService = tokenService;
        _refreshTokenService = refreshTokenService;
        _sessions = sessions;
    }

    public async Task<LoginSessionResponse> LoginAsync(
        LoginUserRequest request,
        CancellationToken cancellationToken = default)
    {
        UserResponse user = await _accountService.LoginAsync(
            request,
            cancellationToken);

        string accessToken = _tokenService.CreateAccessToken(user.Id);

        string refreshToken = _refreshTokenService.GenerateToken();

        string refreshTokenHash =
            _refreshTokenService.HashToken(refreshToken);

        DateTime expiresAtUtc = DateTime.UtcNow.AddDays(30);

        var session = new RefreshSession(
            user.Id,
            refreshTokenHash,
            expiresAtUtc);

        await _sessions.AddAsync(session, cancellationToken);

        return new LoginSessionResponse(
            user,
            accessToken,
            refreshToken);
    }

    public async Task<LoginSessionResponse> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            throw new UnauthorizedAccessException(
                "Invalid refresh token.");
        }

        string tokenHash = _refreshTokenService.HashToken(refreshToken);

        RefreshSession? session =
            await _sessions.GetByTokenHashAsync(
                tokenHash,
                cancellationToken);

        DateTime nowUtc = DateTime.UtcNow;

        if (session is null || !session.IsActive(nowUtc))
        {
            throw new UnauthorizedAccessException(
                "Invalid or expired refresh token.");
        }

        UserResponse? user = await _accountService.GetProfileAsync(
            session.UserId,
            cancellationToken);

        if (user is null)
        {
            throw new UnauthorizedAccessException(
                "User no longer exists.");
        }

        string newAccessToken =
            _tokenService.CreateAccessToken(user.Id);

        string newRefreshToken =
            _refreshTokenService.GenerateToken();

        string newRefreshTokenHash =
            _refreshTokenService.HashToken(newRefreshToken);

        var replacement = new RefreshSession(
            user.Id,
            newRefreshTokenHash,
            nowUtc.AddDays(30));

        bool rotated = await _sessions.TryRotateAsync(
            tokenHash,
            replacement,
            nowUtc,
            cancellationToken);

        if (!rotated)
        {
            throw new UnauthorizedAccessException(
                "Refresh token has already been used or revoked.");
        }

        return new LoginSessionResponse(
            user,
            newAccessToken,
            newRefreshToken);
    }

    public async Task LogoutAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        string tokenHash = _refreshTokenService.HashToken(refreshToken);

        await _sessions.TryRevokeAsync(
            tokenHash,
            DateTime.UtcNow,
            cancellationToken);
    }
}

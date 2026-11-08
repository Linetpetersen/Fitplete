using Fitplete.Application.Account.DTOs;
using Fitplete.Application.Account.Interfaces;
using Fitplete.Application.Account.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fitplete.API.Controllers;

[ApiController]
[Authorize]
[Route("api/account")]
public sealed class AccountController : ControllerBase
{
    private readonly AccountService _accountService;
    private readonly SessionService _sessionService;
    private readonly IRefreshSessionRepository _refreshSessions;

    public AccountController(
        AccountService accountService,
        SessionService sessionService,
        IRefreshSessionRepository refreshSessions)
    {
        _accountService = accountService;
        _sessionService = sessionService;
        _refreshSessions = refreshSessions;
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult<UserResponse>> Register(
        [FromBody] RegisterUserRequest request,
        CancellationToken cancellationToken)
    {
        UserResponse user = await _accountService.RegisterAsync(
            request,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, user);
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginSessionResponse>> Login(
        [FromBody] LoginUserRequest request,
        CancellationToken cancellationToken)
    {
        LoginSessionResponse response =
            await _sessionService.LoginAsync(
                request,
                cancellationToken);

        return Ok(response);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<ActionResult<LoginSessionResponse>> Refresh(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        LoginSessionResponse response =
            await _sessionService.RefreshAsync(
                request.RefreshToken,
                cancellationToken);

        return Ok(response);
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        await _sessionService.LogoutAsync(
            request.RefreshToken,
            cancellationToken);

        return NoContent();
    }

    [HttpGet("me")]
    public async Task<ActionResult<UserResponse>> GetMe(
        CancellationToken cancellationToken)
    {
        Guid userId = GetCurrentUserId();

        UserResponse? user = await _accountService.GetProfileAsync(
            userId,
            cancellationToken);

        if (user is null)
        {
            return NotFound();
        }

        return Ok(user);
    }

    [HttpPut("me")]
    public async Task<ActionResult<UserResponse>> UpdateMe(
        [FromBody] UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        Guid userId = GetCurrentUserId();

        UserResponse user = await _accountService.UpdateProfileAsync(
            userId,
            request,
            cancellationToken);

        return Ok(user);
    }

    [HttpPut("password")]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        Guid userId = GetCurrentUserId();

        await _accountService.ChangePasswordAsync(
            userId,
            request,
            cancellationToken);

        await _refreshSessions.RevokeAllForUserAsync(
            userId,
            cancellationToken);

        return NoContent();
    }

    [HttpDelete("me")]
    public async Task<IActionResult> DeleteAccount(
        CancellationToken cancellationToken)
    {
        Guid userId = GetCurrentUserId();

        await _accountService.DeleteAccountAsync(
            userId,
            cancellationToken);

        return NoContent();
    }

    private Guid GetCurrentUserId()
    {
        string? subject = User.FindFirst("sub")?.Value;

        if (!Guid.TryParse(subject, out Guid userId))
        {
            throw new UnauthorizedAccessException(
                "Invalid user identity.");
        }

        return userId;
    }
}

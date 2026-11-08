namespace Fitplete.Application.Account.DTOs;

public sealed record LoginSessionResponse(
    UserResponse User,
    string AccessToken,
    string RefreshToken);

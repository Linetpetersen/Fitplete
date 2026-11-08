namespace Fitplete.Application.Account.DTOs;

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

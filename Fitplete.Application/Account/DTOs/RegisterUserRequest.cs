namespace Fitplete.Application.Account.DTOs;

public sealed record RegisterUserRequest(
    string UserName,
    string Email,
    string Password,
    DateOnly BirthDate,
    string? Gender,
    decimal? HeightCm,
    decimal? WeightKg);

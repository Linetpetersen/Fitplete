namespace Fitplete.Application.Account.DTOs;

public sealed record UpdateUserRequest(
    string UserName,
    string Email,
    DateOnly BirthDate,
    string? Gender,
    decimal? HeightCm,
    decimal? WeightKg);

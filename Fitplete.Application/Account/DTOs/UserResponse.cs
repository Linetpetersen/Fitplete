namespace Fitplete.Application.Account.DTOs;

public sealed record UserResponse(
    Guid Id,
    string UserName,
    string Email,
    DateOnly BirthDate,
    string? Gender,
    decimal? HeightCm,
    decimal? WeightKg,
    DateTime CreatedAtUtc);

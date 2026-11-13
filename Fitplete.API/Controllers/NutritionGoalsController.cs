using Fitplete.Application.Nutrition.Goals.DTOs;
using Fitplete.Application.Nutrition.Goals.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fitplete.API.Controllers;

[ApiController]
[Authorize]
[Route("api/nutrition/goals")]
public sealed class NutritionGoalsController : ControllerBase
{
    private readonly NutritionGoalService _service;

    public NutritionGoalsController(NutritionGoalService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<NutritionGoalResponse>> Get(
        CancellationToken cancellationToken)
    {
        Guid userId = GetCurrentUserId();
        NutritionGoalResponse result = await _service.GetAsync(
            userId,
            cancellationToken);

        return Ok(result);
    }

    [HttpPut]
    public async Task<ActionResult<NutritionGoalResponse>> Save(
        [FromBody] SaveNutritionGoalRequest request,
        CancellationToken cancellationToken)
    {
        Guid userId = GetCurrentUserId();
        NutritionGoalResponse result = await _service.SaveAsync(
            userId,
            request,
            cancellationToken);

        return Ok(result);
    }

    private Guid GetCurrentUserId()
    {
        string? subject = User.FindFirst("sub")?.Value;

        if (!Guid.TryParse(subject, out Guid userId))
        {
            throw new UnauthorizedAccessException("Invalid user identity.");
        }

        return userId;
    }
}

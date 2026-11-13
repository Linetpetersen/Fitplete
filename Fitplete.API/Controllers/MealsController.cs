using Fitplete.Application.Nutrition.Meals.DTOs;
using Fitplete.Application.Nutrition.Meals.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fitplete.API.Controllers;

[ApiController]
[Authorize]
[Route("api/meals")]
public sealed class MealsController : ControllerBase
{
    private readonly MealService _meals;

    public MealsController(MealService meals)
    {
        _meals = meals;
    }

    [HttpGet("day")]
    public async Task<ActionResult<MealDayResponse>> GetDay(
        [FromQuery] DateOnly? date,
        CancellationToken cancellationToken)
    {
        if (date is null)
        {
            return Problem(statusCode: 400, title: "Bad Request", detail: "A date is required.");
        }

        MealDayResponse result = await _meals.GetDayAsync(
            GetCurrentUserId(),
            date.Value,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MealEntryResponse>>> GetRange(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken cancellationToken)
    {
        if (from is null || to is null)
        {
            return Problem(statusCode: 400, title: "Bad Request", detail: "Both from and to are required.");
        }

        IReadOnlyList<MealEntryResponse> result = await _meals.GetRangeAsync(
            GetCurrentUserId(),
            from.Value,
            to.Value,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MealEntryResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        MealEntryResponse? entry = await _meals.GetByIdAsync(
            GetCurrentUserId(),
            id,
            cancellationToken);

        if (entry is null)
        {
            return NotFound();
        }

        return Ok(entry);
    }

    [HttpPost]
    public async Task<ActionResult<MealEntryResponse>> Create(
        [FromBody] CreateMealEntryRequest request,
        CancellationToken cancellationToken)
    {
        MealEntryResponse entry = await _meals.CreateAsync(
            GetCurrentUserId(),
            request,
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = entry.Id }, entry);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<MealEntryResponse>> Update(
        Guid id,
        [FromBody] UpdateMealEntryRequest request,
        CancellationToken cancellationToken)
    {
        MealEntryResponse entry = await _meals.UpdateAsync(
            GetCurrentUserId(),
            id,
            request,
            cancellationToken);

        return Ok(entry);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _meals.DeleteAsync(
            GetCurrentUserId(),
            id,
            cancellationToken);

        return NoContent();
    }

    private Guid GetCurrentUserId()
    {
        string? subject = User.FindFirst("sub")?.Value;

        if (!Guid.TryParse(subject, out Guid userId) || userId == Guid.Empty)
        {
            throw new UnauthorizedAccessException("Invalid user identity.");
        }

        return userId;
    }
}

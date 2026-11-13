using Fitplete.Application.Nutrition.DTOs;
using Fitplete.Application.Nutrition.Services;
using Fitplete.Domain.Nutrition;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fitplete.API.Controllers;

[ApiController]
[Authorize]
[Route("api/foods")]
public sealed class FoodController : ControllerBase
{
    private readonly FoodService _foodService;

    public FoodController(FoodService foodService)
    {
        _foodService = foodService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<FoodResponse>>> Search(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<FoodResponse> foods =
            await _foodService.SearchAsync(
                search,
                cancellationToken);

        return Ok(foods);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<FoodResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        FoodResponse? food = await _foodService.GetByIdAsync(
            id,
            cancellationToken);

        if (food is null)
        {
            return NotFound();
        }

        return Ok(food);
    }

    [HttpPost]
    public async Task<ActionResult<FoodResponse>> Create(
        [FromBody] CreateFoodRequest request,
        CancellationToken cancellationToken)
    {
        Guid userId = GetCurrentUserId();

        FoodResponse food = await _foodService.CreateAsync(
            request,
            userId,
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = food.Id },
            food);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<FoodResponse>> Update(
        Guid id,
        [FromBody] UpdateFoodRequest request,
        CancellationToken cancellationToken)
    {
        FoodResponse food = await _foodService.UpdateAsync(
            id,
            GetCurrentUserId(),
            request,
            cancellationToken);

        return Ok(food);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _foodService.DeleteAsync(
            id,
            GetCurrentUserId(),
            cancellationToken);

        return NoContent();
    }

    [HttpGet("{id:guid}/nutrition")]
    public async Task<ActionResult<NutritionValues>> Calculate(
        Guid id,
        [FromQuery] decimal grams,
        CancellationToken cancellationToken)
    {
        NutritionValues values =
            await _foodService.CalculateNutritionAsync(
                id,
                grams,
                cancellationToken);

        return Ok(values);
    }

    private Guid GetCurrentUserId()
    {
        string? subject = User.FindFirst("sub")?.Value;

        if (!Guid.TryParse(subject, out Guid userId) || userId == Guid.Empty)
        {
            throw new UnauthorizedAccessException(
                "Invalid user identity.");
        }

        return userId;
    }
}

using Fitplete.Application.Nutrition.MealCatalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fitplete.API.Controllers;

[ApiController]
[Authorize]
[Route("api/meal-catalog")]
public sealed class MealCatalogController : ControllerBase
{
    private readonly IMealCatalogQuery _catalog;

    public MealCatalogController(IMealCatalogQuery catalog)
    {
        _catalog = catalog;
    }

    [HttpGet("search")]
    public async Task<ActionResult<IReadOnlyList<MealCatalogItemResponse>>> Search(
        [FromQuery] string? q,
        [FromQuery] int take = 20,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Trim().Length < 2)
        {
            return Problem(statusCode: 400, title: "Bad Request", detail: "Enter at least two characters.");
        }

        IReadOnlyList<MealCatalogItemResponse> result = await _catalog.SearchAsync(
            q, Math.Clamp(take, 1, 25), cancellationToken);

        return Ok(result);
    }

    [HttpGet("my-foods")]
    public async Task<ActionResult<IReadOnlyList<MealCatalogItemResponse>>> GetMyFoods(
        [FromQuery] int skip = 0,
        [FromQuery] int take = 20,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<MealCatalogItemResponse> result = await _catalog.GetMyFoodsAsync(
            GetUserId(), Math.Max(0, skip), Math.Clamp(take, 1, 25), cancellationToken);

        return Ok(result);
    }

    [HttpGet("my-recipes")]
    public async Task<ActionResult<IReadOnlyList<MealCatalogItemResponse>>> GetMyRecipes(
        [FromQuery] int skip = 0,
        [FromQuery] int take = 20,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<MealCatalogItemResponse> result = await _catalog.GetMyRecipesAsync(
            GetUserId(), Math.Max(0, skip), Math.Clamp(take, 1, 25), cancellationToken);

        return Ok(result);
    }

    [HttpGet("recent")]
    public async Task<ActionResult<IReadOnlyList<MealCatalogItemResponse>>> GetRecent(
        [FromQuery] int take = 20,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<MealCatalogItemResponse> result = await _catalog.GetRecentAsync(
            GetUserId(), Math.Clamp(take, 1, 25), cancellationToken);

        return Ok(result);
    }

    private Guid GetUserId()
    {
        string? subject = User.FindFirst("sub")?.Value;

        if (!Guid.TryParse(subject, out Guid userId) || userId == Guid.Empty)
        {
            throw new UnauthorizedAccessException("Invalid user identity.");
        }

        return userId;
    }
}

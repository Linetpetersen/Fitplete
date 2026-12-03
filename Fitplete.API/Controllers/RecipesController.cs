using Fitplete.Application.Nutrition.DTOs;
using Fitplete.Application.Nutrition.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fitplete.API.Controllers;

[ApiController]
[Authorize]
[Route("api/recipes")]
public sealed class RecipesController : ControllerBase
{
    private readonly RecipeService _recipes;

    public RecipesController(RecipeService recipes)
    {
        _recipes = recipes;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RecipeResponse>>> Search(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<RecipeResponse> recipes = await _recipes.SearchAsync(search, cancellationToken);
        return Ok(recipes);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RecipeResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        RecipeResponse? recipe = await _recipes.GetByIdAsync(id, cancellationToken);
        if (recipe is null)
        {
            return NotFound();
        }
        return Ok(recipe);
    }

    [HttpPost]
    public async Task<ActionResult<RecipeResponse>> Create(
        [FromBody] SaveCompleteRecipeRequest request,
        CancellationToken cancellationToken)
    {
        RecipeResponse recipe = await _recipes.CreateCompleteAsync(
            request, GetCurrentUserId(), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = recipe.Id }, recipe);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<RecipeResponse>> Update(
        Guid id,
        [FromBody] SaveCompleteRecipeRequest request,
        CancellationToken cancellationToken)
    {
        RecipeResponse recipe = await _recipes.UpdateCompleteAsync(
            id, request, GetCurrentUserId(), cancellationToken);
        return Ok(recipe);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, [FromQuery] int? revision, CancellationToken cancellationToken)
    {
        await _recipes.DeleteAsync(id, GetCurrentUserId(), revision, cancellationToken);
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

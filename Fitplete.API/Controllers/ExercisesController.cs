using Fitplete.Application.Training.DTOs;
using Fitplete.Application.Training.Services;
using Fitplete.Domain.Training;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fitplete.API.Controllers;

[ApiController]
[Authorize]
[Route("api/exercises")]
public sealed class ExercisesController : ControllerBase
{
    private readonly ExerciseService _service;

    public ExercisesController(ExerciseService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<ExerciseSearchResponse>> Search(
        [FromQuery] string? search,
        [FromQuery] MuscleGroup? muscleGroup,
        [FromQuery] bool mine = false,
        [FromQuery] int page = 1,
        CancellationToken cancellationToken = default)
    {
        ExerciseSearchResponse result = await _service.SearchAsync(
            GetCurrentUserId(), mine, search, muscleGroup, page, cancellationToken);

        return Ok(result);
    }

    [HttpGet("library")]
    public async Task<ActionResult<ExerciseSearchResponse>> GetLibrary([FromQuery] string? search,
        [FromQuery] MuscleGroup? muscleGroup, [FromQuery] int page = 1, CancellationToken cancellationToken = default)
    {
        return Ok(await _service.GetLibraryAsync(GetCurrentUserId(), search, muscleGroup, page, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ExerciseResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        ExerciseResponse? exercise = await _service.GetByIdAsync(
            id, GetCurrentUserId(), cancellationToken);

        if (exercise is null)
        {
            return NotFound();
        }

        return Ok(exercise);
    }

    [HttpPost]
    public async Task<ActionResult<ExerciseResponse>> Create(
        [FromBody] CreateExerciseRequest request,
        CancellationToken cancellationToken)
    {
        ExerciseResponse exercise = await _service.CreateAsync(
            request, GetCurrentUserId(), cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = exercise.Id }, exercise);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ExerciseResponse>> Update(
        Guid id,
        [FromBody] UpdateExerciseRequest request,
        CancellationToken cancellationToken)
    {
        ExerciseResponse exercise = await _service.UpdateAsync(
            id, request, GetCurrentUserId(), cancellationToken);

        return Ok(exercise);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _service.DeleteAsync(id, GetCurrentUserId(), cancellationToken);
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

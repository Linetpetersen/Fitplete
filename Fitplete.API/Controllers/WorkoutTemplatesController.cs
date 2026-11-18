using Fitplete.Application.Training.DTOs;
using Fitplete.Application.Training.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fitplete.API.Controllers;

[ApiController]
[Authorize]
[Route("api/workout-templates")]
public sealed class WorkoutTemplatesController : ControllerBase
{
    private readonly WorkoutTemplateService _service;

    public WorkoutTemplatesController(WorkoutTemplateService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<WorkoutTemplateSearchResponse>> GetPage(
        [FromQuery] int page = 1,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _service.GetPageAsync(GetUserId(), page, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<WorkoutTemplateResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        WorkoutTemplateResponse? template = await _service.GetByIdAsync(
            id, GetUserId(), cancellationToken);
        if (template is null)
        {
            return NotFound();
        }

        return Ok(template);
    }

    [HttpPost]
    public async Task<ActionResult<WorkoutTemplateResponse>> Create(
        [FromBody] SaveWorkoutTemplateRequest request,
        CancellationToken cancellationToken)
    {
        WorkoutTemplateResponse result = await _service.CreateAsync(
            request, GetUserId(), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<WorkoutTemplateResponse>> Update(
        Guid id,
        [FromBody] SaveWorkoutTemplateRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _service.UpdateAsync(id, request, GetUserId(), cancellationToken));
    }

    [HttpPost("{id:guid}/duplicate")]
    public async Task<ActionResult<WorkoutTemplateResponse>> Duplicate(
        Guid id,
        CancellationToken cancellationToken)
    {
        WorkoutTemplateResponse copy = await _service.DuplicateAsync(
            id, GetUserId(), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = copy.Id }, copy);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id, [FromQuery] int? revision, CancellationToken cancellationToken)
    {
        await _service.DeleteAsync(id, GetUserId(), revision, cancellationToken);
        return NoContent();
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

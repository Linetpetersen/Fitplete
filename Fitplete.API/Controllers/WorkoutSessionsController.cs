using Fitplete.Application.Training.DTOs;
using Fitplete.Application.Training.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fitplete.API.Controllers;

[ApiController]
[Authorize]
[Route("api/workout-sessions")]
public sealed class WorkoutSessionsController : ControllerBase
{
    private readonly WorkoutSessionService _service;

    public WorkoutSessionsController(WorkoutSessionService service)
    {
        _service = service;
    }

    [HttpGet("active")]
    public async Task<ActionResult<WorkoutSessionResponse>> GetActive(CancellationToken cancellationToken)
    {
        WorkoutSessionResponse? session = await _service.GetActiveAsync(GetUserId(), cancellationToken);
        return session is null ? NotFound() : Ok(session);
    }

    [HttpGet("day")]
    public async Task<ActionResult<IReadOnlyList<WorkoutSessionSummaryResponse>>> GetForDate(
        [FromQuery] DateOnly date, CancellationToken cancellationToken)
    {
        return Ok(await _service.GetCompletedForDateAsync(GetUserId(), date, cancellationToken));
    }

    [HttpGet("calendar")]
    public async Task<ActionResult<IReadOnlyList<WorkoutCalendarEntryResponse>>> GetCalendar(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        CancellationToken cancellationToken)
    {
        return Ok(await _service.GetCalendarAsync(GetUserId(), from, to, cancellationToken));
    }

    [HttpGet("history")]
    public async Task<ActionResult<WorkoutHistoryPageResponse>> GetHistory(
        [FromQuery] int page = 1, CancellationToken cancellationToken = default)
    {
        return Ok(await _service.GetHistoryAsync(GetUserId(), page, cancellationToken));
    }

    [HttpGet("{id:guid}/progress")]
    public async Task<ActionResult<IReadOnlyList<WorkoutExerciseProgressResponse>>> GetProgress(
        Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _service.GetProgressAsync(id, GetUserId(), cancellationToken));
    }

    [HttpPost("{id:guid}/repeat")]
    public async Task<ActionResult<WorkoutSessionResponse>> Repeat(
        Guid id, [FromBody] RepeatWorkoutSessionRequest request,
        CancellationToken cancellationToken)
    {
        WorkoutSessionResponse session = await _service.RepeatNowAsync(
            id, GetUserId(), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = session.Id }, session);
    }

    [HttpPut("{id:guid}/completed")]
    public async Task<ActionResult<WorkoutSessionResponse>> EditCompleted(
        Guid id, [FromBody] SaveWorkoutSessionRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _service.EditCompletedAsync(id, GetUserId(), request, cancellationToken));
    }

    [HttpDelete("{id:guid}/completed")]
    public async Task<IActionResult> DeleteCompleted(
        Guid id, [FromQuery] int revision, CancellationToken cancellationToken)
    {
        await _service.DeleteCompletedAsync(id, GetUserId(), revision, cancellationToken);
        return NoContent();
    }

    [HttpGet("profile")]
    public async Task<ActionResult<WorkoutTrainingProfileResponse>> GetProfile([FromQuery] int page = 1,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _service.GetProfileAsync(GetUserId(), page, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<WorkoutSessionResponse>> GetById(
        Guid id, CancellationToken cancellationToken)
    {
        WorkoutSessionResponse? session = await _service.GetByIdAsync(id, GetUserId(), cancellationToken);
        return session is null ? NotFound() : Ok(session);
    }

    [HttpPost("start")]
    public async Task<ActionResult<WorkoutSessionResponse>> Start(
        [FromBody] StartWorkoutSessionRequest request, CancellationToken cancellationToken)
    {
        WorkoutSessionResponse session = await _service.StartNowAsync(
            GetUserId(), request.TemplateId, request.Title, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = session.Id }, session);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<WorkoutSessionResponse>> Save(
        Guid id, [FromBody] SaveWorkoutSessionRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _service.SaveAsync(id, GetUserId(), request, cancellationToken));
    }

    [HttpPost("{id:guid}/finish")]
    public async Task<ActionResult<WorkoutSessionResponse>> Finish(
        Guid id, [FromBody] FinishWorkoutSessionRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _service.FinishAsync(id, GetUserId(), request, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Discard(
        Guid id, [FromQuery] int revision, CancellationToken cancellationToken)
    {
        await _service.DiscardAsync(id, GetUserId(), revision, cancellationToken);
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

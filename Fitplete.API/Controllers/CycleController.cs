using Fitplete.Application.Cycle;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fitplete.API.Controllers;

[ApiController]
[Authorize]
[Route("api/cycle")]
public sealed class CycleController(CycleService cycle) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<CycleOverviewResponse>> Get([FromQuery] DateOnly date, CancellationToken ct) =>
        Ok(await cycle.GetOverviewAsync(UserId(), date, ct));

    [HttpGet("calendar")]
    public async Task<ActionResult<IReadOnlyList<CycleCalendarResponse>>> Calendar([FromQuery] DateOnly from, [FromQuery] DateOnly to, CancellationToken ct) =>
        Ok(await cycle.GetCalendarAsync(UserId(), from, to, ct));

    [HttpGet("statistics")]
    public async Task<ActionResult<CycleStatisticsResponse>> Statistics(CancellationToken ct) =>
        Ok(await cycle.GetStatisticsAsync(UserId(), ct));

    [HttpGet("symptom-outlook")]
    public async Task<ActionResult<CycleSymptomOutlookResponse>> SymptomOutlook(CancellationToken ct) =>
        Ok(await cycle.GetSymptomOutlookAsync(UserId(), ct));

    [HttpGet("periods")]
    public async Task<ActionResult<PeriodPageResponse>> Periods([FromQuery] int page = 1, CancellationToken ct = default) =>
        Ok(await cycle.GetPeriodsAsync(UserId(), page, ct));

    [HttpGet("periods/{id:guid}")]
    public async Task<ActionResult<PeriodEditResponse>> Period(Guid id, CancellationToken ct) =>
        Ok(await cycle.GetPeriodAsync(UserId(), id, ct));

    [HttpPut("settings")]
    public async Task<ActionResult<CycleMutationResponse>> Settings(SaveCycleSettingsRequest request, CancellationToken ct) =>
        Ok(await cycle.SaveSettingsAsync(UserId(), request, ct));

    [HttpPost("periods")]
    public async Task<ActionResult<CycleMutationResponse>> CreatePeriod(SavePeriodRequest request, CancellationToken ct)
    {
        var saved = await cycle.SavePeriodAsync(UserId(), null, request, ct);
        return CreatedAtAction(nameof(Period), new { id = saved.PeriodId }, saved);
    }

    [HttpPut("periods/{id:guid}")]
    public async Task<ActionResult<CycleMutationResponse>> UpdatePeriod(Guid id, SavePeriodRequest request, CancellationToken ct) =>
        Ok(await cycle.SavePeriodAsync(UserId(), id, request, ct));

    [HttpPost("periods/start")]
    public async Task<ActionResult<CycleMutationResponse>> StartPeriod(StartPeriodRequest request, CancellationToken ct)
    {
        var saved = await cycle.StartPeriodAsync(UserId(), request, ct);
        return CreatedAtAction(nameof(Period), new { id = saved.PeriodId }, saved);
    }

    [HttpDelete("periods/{id:guid}")]
    public async Task<ActionResult<CycleMutationResponse>> DeletePeriod(Guid id, [FromQuery] int? revision, CancellationToken ct) =>
        Ok(await cycle.DeletePeriodAsync(UserId(), id, revision, ct));

    [HttpPost("periods/{id:guid}/stop")]
    public async Task<ActionResult<CycleMutationResponse>> StopPeriod(Guid id, StopPeriodRequest request, CancellationToken ct) =>
        Ok(await cycle.StopPeriodAsync(UserId(), id, request, ct));

    [HttpPut("days/{date}")]
    public async Task<ActionResult<CycleMutationResponse>> SaveDay(DateOnly date, SaveCycleDayRequest request, CancellationToken ct) =>
        Ok(await cycle.SaveDayAsync(UserId(), date, request, ct));

    private Guid UserId()
    {
        if (!Guid.TryParse(User.FindFirst("sub")?.Value, out Guid userId) || userId == Guid.Empty)
            throw new UnauthorizedAccessException("Invalid user identity.");
        return userId;
    }
}

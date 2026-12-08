using Inventory.System.Api.Contracts.ReportSchedules;
using Inventory.System.Api.Extensions;
using Inventory.System.Api.Options;
using Inventory.System.Application.Interfaces.Services;
using Inventory.System.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Inventory.System.Api.Controllers;

[ApiController]
[Route("api/report-schedules")]
[Authorize(Roles = nameof(UserRole.Administrator))]
public class ReportSchedulesController : ControllerBase
{
    private readonly IReportScheduleService _scheduleService;

    public ReportSchedulesController(IReportScheduleService scheduleService)
    {
        _scheduleService = scheduleService;
    }

    // NameClaimType is "sub", which holds the user id (Program.cs)
    private int CurrentUserId => int.Parse(User.Identity!.Name!);

    [HttpGet]
    public async Task<IActionResult> GetReportSchedules() => Ok(await _scheduleService.GetReportSchedulesAsync());

    [HttpPost]
    public async Task<IActionResult> CreateReportSchedule([FromBody] SaveReportScheduleRequest request)
    {
        var result = await _scheduleService.CreateReportScheduleAsync(request.ToCommand(), CurrentUserId);
        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, new CreatedReportScheduleResponse(result.Value))
            : result.Error!.ToProblem();
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateReportSchedule(Guid id, [FromBody] SaveReportScheduleRequest request)
    {
        var result = await _scheduleService.UpdateReportScheduleAsync(id, request.ToCommand());
        return result.IsSuccess ? NoContent() : result.Error!.ToProblem();
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> SetReportScheduleStatus(Guid id, [FromBody] SetReportScheduleStatusRequest request)
    {
        var result = await _scheduleService.SetReportScheduleIsActiveAsync(id, request.IsActive);
        return result.IsSuccess ? NoContent() : result.Error!.ToProblem();
    }

    // Called once a day by .github/workflows/scheduled-reports.yml. A failed report answers 500 so the workflow fails too.
    // No CancellationToken: if the caller stops waiting, the run still finishes and saves what it sent.
    [HttpPost("run")]
    [AllowAnonymous]
    [EnableRateLimiting("report-run")]
    public async Task<IActionResult> RunDueReports(
        [FromHeader(Name = ReportRunOptions.HeaderName)] string? key,
        [FromServices] IOptions<ReportRunOptions> options,
        [FromServices] IReportRunService runService)
    {
        if (!options.Value.Accepts(key))
        {
            return Unauthorized();
        }

        var summary = await runService.RunDueReportsAsync();
        return StatusCode(summary.Failed == 0 ? StatusCodes.Status200OK : StatusCodes.Status500InternalServerError, summary);
    }
}

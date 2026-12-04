using Inventory.System.Api.Contracts.Cash;
using Inventory.System.Api.Extensions;
using Inventory.System.Application.Interfaces.Services;
using Inventory.System.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.System.Api.Controllers;

[ApiController]
[Route("api/cash")]
[Authorize(Roles = $"{nameof(UserRole.Administrator)},{nameof(UserRole.Clerk)}")]
public class CashController : ControllerBase
{
    private readonly ICashService _cashService;

    public CashController(ICashService cashService)
    {
        _cashService = cashService;
    }

    // NameClaimType is "sub", which holds the user id (Program.cs)
    private int CurrentUserId => int.Parse(User.Identity!.Name!);

    private bool IsAdministrator => User.IsInRole(nameof(UserRole.Administrator));

    [HttpPost("shifts")]
    public async Task<IActionResult> OpenCashShift([FromBody] OpenCashShiftRequest request)
    {
        var result = await _cashService.OpenCashShiftAsync(request.ToCommand(), CurrentUserId);
        if (!result.IsSuccess)
        {
            return result.Error!.ToProblem();
        }

        return CreatedAtAction(nameof(GetCashShiftById), new { id = result.Value }, new CreatedCashShiftResponse(result.Value));
    }

    [HttpGet("shifts/open")]
    public async Task<IActionResult> GetOpenCashShift()
    {
        var result = await _cashService.GetOpenCashShiftAsync();
        return result.IsSuccess ? Ok(result.Value) : result.Error!.ToProblem();
    }

    [HttpPost("shifts/{id:guid}/closing")]
    public async Task<IActionResult> CloseCashShift(Guid id, [FromBody] CloseCashShiftRequest request)
    {
        var result = await _cashService.CloseCashShiftAsync(request.ToCommand(id), CurrentUserId, IsAdministrator);
        if (!result.IsSuccess)
        {
            return result.Error!.ToProblem();
        }

        return CreatedAtAction(nameof(GetCashShiftById), new { id }, result.Value);
    }

    [HttpGet("shifts")]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<IActionResult> GetCashShifts([FromQuery] GetCashShiftsQuery query, CancellationToken ct)
    {
        return Ok(await _cashService.GetPaginatedCashShiftsAsync(query.ToFilters(), ct));
    }

    [HttpGet("shifts/{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<IActionResult> GetCashShiftById(Guid id)
    {
        var result = await _cashService.GetCashShiftByIdAsync(id);
        return result.IsSuccess ? Ok(result.Value) : result.Error!.ToProblem();
    }

    [HttpGet("cut")]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<IActionResult> GetCashCut([FromQuery] GetCashCutQuery query, CancellationToken ct)
    {
        var result = await _cashService.GetCashCutAsync(query.ToFilters(), ct);
        return result.IsSuccess ? Ok(result.Value) : result.Error!.ToProblem();
    }
}

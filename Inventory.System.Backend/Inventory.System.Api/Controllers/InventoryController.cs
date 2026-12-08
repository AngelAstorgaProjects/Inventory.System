using Inventory.System.Api.Contracts.Inventory;
using Inventory.System.Api.Extensions;
using Inventory.System.Application.Interfaces.Services;
using Inventory.System.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.System.Api.Controllers;

[ApiController]
[Route("api/inventory")]
[Authorize(Roles = nameof(UserRole.Administrator))]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;

    public InventoryController(IInventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    // NameClaimType is "sub", which holds the user id (Program.cs)
    private int CurrentUserId => int.Parse(User.Identity!.Name!);

    [HttpGet("movements")]
    public async Task<IActionResult> GetStockMovements([FromQuery] GetStockMovementsQuery query, CancellationToken ct)
    {
        return Ok(await _inventoryService.GetPaginatedStockMovementsAsync(query.ToFilters(), ct));
    }

    [HttpGet("movements/export")]
    public async Task<IActionResult> ExportStockMovements([FromQuery] ExportStockMovementsQuery query, CancellationToken ct)
    {
        var result = await _inventoryService.ExportStockMovementsAsync(query.ToFilters(), CurrentUserId, ct);
        return result.IsSuccess
            ? File(result.Value!.Content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
            : result.Error!.ToProblem();
    }

    [HttpGet("movements/{id:guid}")]
    public async Task<IActionResult> GetStockMovementById(Guid id)
    {
        var result = await _inventoryService.GetStockMovementByIdAsync(id);
        return result.IsSuccess ? Ok(result.Value) : result.Error!.ToProblem();
    }

    [HttpPost("entries")]
    public async Task<IActionResult> RegisterEntry([FromBody] RegisterEntryRequest request)
    {
        var result = await _inventoryService.RegisterEntryAsync(request.ToCommand(), CurrentUserId);
        if (!result.IsSuccess)
        {
            return result.Error!.ToProblem();
        }

        // An entry creates one movement per line, so there is no single Location to point at
        return StatusCode(StatusCodes.Status201Created, new CreatedStockMovementsResponse(result.Value!));
    }

    [HttpPost("adjustments")]
    public async Task<IActionResult> AdjustStock([FromBody] AdjustStockRequest request)
    {
        var result = await _inventoryService.AdjustStockAsync(request.ToCommand(), CurrentUserId);
        if (!result.IsSuccess)
        {
            return result.Error!.ToProblem();
        }

        return StatusCode(StatusCodes.Status201Created, new CreatedStockMovementsResponse(result.Value!));
    }
}

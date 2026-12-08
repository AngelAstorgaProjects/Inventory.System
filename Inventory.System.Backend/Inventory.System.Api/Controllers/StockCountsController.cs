using Inventory.System.Api.Contracts.StockCounts;
using Inventory.System.Api.Extensions;
using Inventory.System.Application.Interfaces.Services;
using Inventory.System.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.System.Api.Controllers;

[ApiController]
[Route("api/stock-counts")]
[Authorize(Roles = nameof(UserRole.Administrator))]
public class StockCountsController : ControllerBase
{
    private readonly IStockCountService _stockCountService;

    public StockCountsController(IStockCountService stockCountService)
    {
        _stockCountService = stockCountService;
    }

    // NameClaimType is "sub", which holds the user id (Program.cs)
    private int CurrentUserId => int.Parse(User.Identity!.Name!);

    [HttpGet]
    public async Task<IActionResult> GetStockCounts([FromQuery] GetStockCountsQuery query, CancellationToken ct)
    {
        return Ok(await _stockCountService.GetPaginatedStockCountsAsync(query.ToFilters(), ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetStockCountById(Guid id)
    {
        var result = await _stockCountService.GetStockCountByIdAsync(id);
        return result.IsSuccess ? Ok(result.Value) : result.Error!.ToProblem();
    }

    [HttpPost]
    public async Task<IActionResult> RegisterStockCount([FromBody] RegisterStockCountRequest request)
    {
        var result = await _stockCountService.RegisterStockCountAsync(request.ToCommand(), CurrentUserId);
        if (!result.IsSuccess)
        {
            return result.Error!.ToProblem();
        }

        return CreatedAtAction(nameof(GetStockCountById), new { id = result.Value }, new CreatedStockCountResponse(result.Value));
    }

    [HttpPost("{id:guid}/resolutions")]
    public async Task<IActionResult> ResolveStockCount(Guid id, [FromBody] ResolveStockCountRequest request)
    {
        var result = await _stockCountService.ResolveStockCountAsync(request.ToCommand(id), CurrentUserId);
        return result.IsSuccess ? NoContent() : result.Error!.ToProblem();
    }
}

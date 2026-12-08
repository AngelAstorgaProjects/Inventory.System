using Inventory.System.Api.Contracts.Sales;
using Inventory.System.Api.Extensions;
using Inventory.System.Application.Interfaces.Services;
using Inventory.System.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.System.Api.Controllers;

[ApiController]
[Route("api/sales")]
[Authorize(Roles = $"{nameof(UserRole.Administrator)},{nameof(UserRole.Clerk)}")]
public class SalesController : ControllerBase
{
    private readonly ISaleService _saleService;

    public SalesController(ISaleService saleService)
    {
        _saleService = saleService;
    }

    // NameClaimType is "sub", which holds the user id (Program.cs)
    private int CurrentUserId => int.Parse(User.Identity!.Name!);

    [HttpPost]
    public async Task<IActionResult> RegisterSale([FromBody] RegisterSaleRequest request)
    {
        var result = await _saleService.RegisterSaleAsync(request.ToCommand(), CurrentUserId);
        if (!result.IsSuccess)
        {
            return result.Error!.ToProblem();
        }

        return CreatedAtAction(nameof(GetSaleById), new { id = result.Value!.Id }, result.Value);
    }

    [HttpPost("offline")]
    public async Task<IActionResult> RegisterOfflineSale([FromBody] RegisterOfflineSaleRequest request)
    {
        var result = await _saleService.RegisterOfflineSaleAsync(request.ToCommand(), CurrentUserId, User.IsInRole(nameof(UserRole.Administrator)));
        if (!result.IsSuccess)
        {
            return result.Error!.ToProblem();
        }

        return CreatedAtAction(nameof(GetSaleById), new { id = result.Value!.Id }, result.Value);
    }

    [HttpGet]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<IActionResult> GetSales([FromQuery] GetSalesQuery query, CancellationToken ct)
    {
        return Ok(await _saleService.GetPaginatedSalesAsync(query.ToFilters(), ct));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<IActionResult> GetSaleById(Guid id)
    {
        var result = await _saleService.GetSaleByIdAsync(id);
        return result.IsSuccess ? Ok(result.Value) : result.Error!.ToProblem();
    }
}

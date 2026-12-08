using Inventory.System.Api.Contracts.Sales;
using Inventory.System.Api.Extensions;
using Inventory.System.Api.Streaming;
using Inventory.System.Application.Common.Errors;
using Inventory.System.Application.Interfaces.Services;
using Inventory.System.Domain.Enums;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Inventory.System.Api.Controllers;

[ApiController]
[Route("api/sales")]
[Authorize(Roles = $"{nameof(UserRole.Administrator)},{nameof(UserRole.Clerk)}")]
public class SalesController : ControllerBase
{
    private static readonly TimeSpan ScanPingEvery = TimeSpan.FromSeconds(15);

    private readonly ISaleService _saleService;
    private readonly IScanRelay _scanRelay;

    public SalesController(ISaleService saleService, IScanRelay scanRelay)
    {
        _saleService = saleService;
        _scanRelay = scanRelay;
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

    // The computer keeps this open to get the barcodes that the same user scans on the phone.
    // Without HTTP metrics: a request of minutes would distort the durations.
    [HttpGet("scans")]
    [DisableHttpMetrics]
    [EnableCors(ScanStream.CorsPolicy)]
    public IResult ListenToScans(
        [FromQuery] long? openedAt,
        [FromServices] IOptionsMonitor<JwtBearerOptions> jwtOptions,
        [FromServices] TimeProvider time,
        [FromServices] IHostApplicationLifetime application)
    {
        // Until the API stops accepting the token, so the client has to renew it. Closing before, at "exp",
        // would let it come back with the same token again and again.
        var expiresAt = DateTimeOffset.FromUnixTimeSeconds(long.Parse(User.FindFirst("exp")!.Value));
        var clockSkew = jwtOptions.Get(JwtBearerDefaults.AuthenticationScheme).TokenValidationParameters.ClockSkew;
        var now = time.GetUtcNow();
        var lifetime = expiresAt + clockSkew + TimeSpan.FromSeconds(1) - now;

        // Asks the proxies not to hold the events
        Response.Headers["X-Accel-Buffering"] = "no";
        return TypedResults.ServerSentEvents(
            ScanStream.ReadAsync(_scanRelay, CurrentUserId, openedAt ?? now.ToUnixTimeMilliseconds(), lifetime, ScanPingEvery, application.ApplicationStopping));
    }

    [HttpPost("scans")]
    public IActionResult PublishScan([FromBody] PublishScanRequest request) =>
        _scanRelay.Publish(CurrentUserId, request.Barcode) ? NoContent() : SaleErrors.NoScanListener.ToProblem();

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

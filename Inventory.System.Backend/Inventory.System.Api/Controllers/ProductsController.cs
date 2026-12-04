using Inventory.System.Api.Contracts.Products;
using Inventory.System.Api.Extensions;
using Inventory.System.Application.Interfaces.Services;
using Inventory.System.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.System.Api.Controllers;

[ApiController]
[Route("api/products")]
[Authorize]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    [HttpGet]
    public async Task<IActionResult> GetProducts([FromQuery] GetProductsQuery query, CancellationToken ct)
    {
        return Ok(await _productService.GetPaginatedProductsAsync(query.ToFilters(), ct));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetProductById(int id)
    {
        var result = await _productService.GetProductByIdAsync(id);
        return result.IsSuccess ? Ok(result.Value) : result.Error!.ToProblem();
    }

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<IActionResult> CreateProduct([FromBody] SaveProductRequest request)
    {
        var result = await _productService.CreateProductAsync(request.ToCommand());
        if (!result.IsSuccess)
        {
            return result.Error!.ToProblem();
        }

        return CreatedAtAction(nameof(GetProductById), new { id = result.Value }, new CreatedProductResponse(result.Value));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<IActionResult> UpdateProduct(int id, [FromBody] SaveProductRequest request)
    {
        var result = await _productService.UpdateProductAsync(id, request.ToCommand());
        return result.IsSuccess ? NoContent() : result.Error!.ToProblem();
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<IActionResult> SetProductStatus(int id, [FromBody] SetProductStatusRequest request)
    {
        var result = await _productService.SetProductIsActiveAsync(id, request.IsActive);
        return result.IsSuccess ? NoContent() : result.Error!.ToProblem();
    }
}

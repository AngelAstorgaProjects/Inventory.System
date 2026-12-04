using Inventory.System.Application.Common.Errors;
using Inventory.System.Application.Common.Models.ProductModels;
using Inventory.System.Application.Services;
using Inventory.System.Tests.Unit.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace Inventory.System.Tests.Unit.Products;

// Each test describes a situation in the database through the fake and checks the service's answer.
public sealed class ProductServiceTests
{
    private static readonly SaveProductCommand Command = new(" Agua 1L ", 12.50m, "7501");

    private readonly FakeProductRepository _products = new();
    private readonly ProductService _service;

    public ProductServiceTests()
    {
        _service = new ProductService(_products, NullLogger<ProductService>.Instance);
    }

    [Fact]
    public async Task Create_WithFreeBarcode_ReturnsNewIdAndSendsTrimmedData()
    {
        var result = await _service.CreateProductAsync(Command);

        Assert.True(result.IsSuccess);
        Assert.Equal(FakeProductRepository.NewProductId, result.Value);
        Assert.Equal("Agua 1L", Assert.Single(_products.Created).Name);
    }

    [Fact]
    public async Task Create_WhenBarcodeInUse_ReturnsBarcodeAlreadyExists()
    {
        _products.BarcodeInUse = true;

        var result = await _service.CreateProductAsync(Command);

        Assert.Equal(ProductErrors.BarcodeAlreadyExists, result.Error);
    }

    [Fact]
    public async Task Create_WithInvalidData_ThrowsBeforeCallingTheRepository()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _service.CreateProductAsync(new SaveProductCommand("Agua", -1m, "123")));

        Assert.Empty(_products.Created);
    }

    [Fact]
    public async Task Update_WhenProductExists_SucceedsWithTheIdFromTheRoute()
    {
        var result = await _service.UpdateProductAsync(3, Command);

        Assert.True(result.IsSuccess);
        Assert.Equal(3, Assert.Single(_products.Updated).Id);
    }

    [Fact]
    public async Task Update_WhenProductDoesNotExist_ReturnsNotFound()
    {
        _products.ProductExists = false;

        var result = await _service.UpdateProductAsync(3, Command);

        Assert.Equal(ProductErrors.ProductNotFound, result.Error);
    }

    [Fact]
    public async Task Update_WhenBarcodeInUse_ReturnsBarcodeAlreadyExists()
    {
        _products.BarcodeInUse = true;

        var result = await _service.UpdateProductAsync(3, Command);

        Assert.Equal(ProductErrors.BarcodeAlreadyExists, result.Error);
    }

    [Fact]
    public async Task GetById_WhenProductExists_ReturnsTheDetail()
    {
        var detail = new ProductDetail(4, "Agua", 10m, 3, "123", true, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch);
        _products.StoredProduct = detail;

        var result = await _service.GetProductByIdAsync(4);

        Assert.True(result.IsSuccess);
        Assert.Equal(detail, result.Value);
    }

    [Fact]
    public async Task GetById_WhenProductDoesNotExist_ReturnsNotFound()
    {
        var result = await _service.GetProductByIdAsync(99);

        Assert.Equal(ProductErrors.ProductNotFound, result.Error);
    }

    [Fact]
    public async Task SetIsActive_WhenProductExists_Succeeds()
    {
        var result = await _service.SetProductIsActiveAsync(4, false);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task SetIsActive_WhenProductDoesNotExist_ReturnsNotFound()
    {
        _products.ProductExists = false;

        var result = await _service.SetProductIsActiveAsync(99, false);

        Assert.Equal(ProductErrors.ProductNotFound, result.Error);
    }
}

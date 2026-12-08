using Inventory.System.Application.Common.Errors;
using Inventory.System.Application.Common.Models.InventoryModels;
using Inventory.System.Application.Services;
using Inventory.System.Domain.Entities;
using Inventory.System.Domain.Enums;
using Inventory.System.Tests.Unit.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace Inventory.System.Tests.Unit.Inventory;

public sealed class InventoryServiceTests
{
    private const int UserId = 9;

    private readonly FakeInventoryRepository _inventory = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly InventoryService _service;

    public InventoryServiceTests()
    {
        _service = new InventoryService(_inventory, _unitOfWork, NullLogger<InventoryService>.Instance);
    }

    private static RegisterEntryCommand Entry(params (int ProductId, int Quantity)[] lines) =>
        new(lines.Select(line => new EntryLine(line.ProductId, line.Quantity)).ToList(), "Compra");

    private static AdjustStockCommand Adjustment(params (int ProductId, int ActualStock)[] lines) =>
        new(lines.Select(line => new AdjustmentLine(line.ProductId, line.ActualStock)).ToList(), "Conteo");

    // --- Entry ---

    [Fact]
    public async Task Entry_OfSeveralProducts_SavesOneMovementPerLine_InOneTransaction()
    {
        _inventory.AddProduct(1, stock: 10);
        _inventory.AddProduct(2, stock: 0);

        var result = await _service.RegisterEntryAsync(Entry((1, 5), (2, 3)), UserId);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.Count);
        Assert.Equal(1, _unitOfWork.Transactions);
        Assert.Equal([1, 2], Assert.Single(_inventory.Locked));
        Assert.Collection(_inventory.Created,
            first => Assert.Equal((1, 10, 15, UserId, "Compra"), (first.ProductId, first.PreviousStock, first.NewStock, first.UserId, first.Reason)),
            second => Assert.Equal((2, 0, 3), (second.ProductId, second.PreviousStock, second.NewStock)));
    }

    [Fact]
    public async Task Entry_UpdatesTheStockThenSavesTheMovement_ForEachLine()
    {
        _inventory.AddProduct(1, stock: 10);
        _inventory.AddProduct(2, stock: 0);

        await _service.RegisterEntryAsync(Entry((1, 5), (2, 3)), UserId);

        Assert.Equal(["stock:1", "movement:1", "stock:2", "movement:2"], _inventory.Writes);
    }

    [Fact]
    public async Task Entry_WhenTheStockChangedWithoutLock_ThrowsBeforeSavingTheMovement()
    {
        _inventory.AddProduct(1, stock: 10);
        _inventory.StockChanged = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.RegisterEntryAsync(Entry((1, 5)), UserId));

        Assert.Equal(["stock:1"], _inventory.Writes);
    }

    [Fact]
    public async Task Entry_WithAMissingProduct_ReturnsNotFound_AndSavesNothing()
    {
        _inventory.AddProduct(1, stock: 10);

        var result = await _service.RegisterEntryAsync(Entry((1, 5), (2, 3)), UserId);

        Assert.Equal(ProductErrors.ProductNotFound, result.Error);
        Assert.Empty(_inventory.Created);
    }

    [Fact]
    public async Task Entry_WithAnInactiveProduct_ReturnsProductInactive_AndSavesNothing()
    {
        _inventory.AddProduct(1, stock: 10);
        _inventory.AddProduct(2, stock: 0, isActive: false);

        var result = await _service.RegisterEntryAsync(Entry((1, 5), (2, 3)), UserId);

        Assert.Equal(InventoryErrors.ProductInactive("Producto 2"), result.Error);
        Assert.Empty(_inventory.Created);
    }

    [Fact]
    public async Task Entry_WithAnInvalidLine_ThrowsBeforeSavingAnyLine()
    {
        _inventory.AddProduct(1, stock: 10);
        _inventory.AddProduct(2, stock: 0);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _service.RegisterEntryAsync(Entry((1, 5), (2, 0)), UserId));

        Assert.Empty(_inventory.Created);
    }

    // --- Adjustment ---

    [Fact]
    public async Task Adjust_SetsTheActualStock_FromTheLockedStock()
    {
        _inventory.AddProduct(1, stock: 10);

        var result = await _service.AdjustStockAsync(Adjustment((1, 7)), UserId);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, _unitOfWork.Transactions);
        var movement = Assert.Single(_inventory.Created);
        Assert.Equal((StockMovementType.Adjustment, 10, 7, UserId), (movement.Type, movement.PreviousStock, movement.NewStock, movement.UserId));
        Assert.Equal(["stock:1", "movement:1"], _inventory.Writes);
    }

    [Fact]
    public async Task Adjust_SeveralProducts_SavesOneMovementPerLine_InOneTransaction()
    {
        _inventory.AddProduct(1, stock: 10);
        _inventory.AddProduct(2, stock: 0);

        var result = await _service.AdjustStockAsync(Adjustment((1, 7), (2, 3)), UserId);

        Assert.Equal(2, result.Value!.Count);
        Assert.Equal(1, _unitOfWork.Transactions);
        Assert.Equal([1, 2], Assert.Single(_inventory.Locked));
        Assert.Equal([(1, 10, 7), (2, 0, 3)], _inventory.Created.Select(m => (m.ProductId, m.PreviousStock, m.NewStock)));
    }

    [Fact]
    public async Task Adjust_WithALineAtTheRecordedStock_ReturnsAdjustmentWithoutChange_AndSavesNothing()
    {
        _inventory.AddProduct(1, stock: 10);
        _inventory.AddProduct(2, stock: 4);

        var result = await _service.AdjustStockAsync(Adjustment((1, 7), (2, 4)), UserId);

        Assert.Equal(InventoryErrors.AdjustmentWithoutChange("Producto 2"), result.Error);
        Assert.Empty(_inventory.Created);
    }

    [Fact]
    public async Task Adjust_WhenProductMissing_ReturnsNotFound()
    {
        var result = await _service.AdjustStockAsync(Adjustment((1, 3)), UserId);

        Assert.Equal(ProductErrors.ProductNotFound, result.Error);
    }

    [Fact]
    public async Task Adjust_WhenProductInactive_ReturnsProductInactive()
    {
        _inventory.AddProduct(1, stock: 10, isActive: false);

        var result = await _service.AdjustStockAsync(Adjustment((1, 3)), UserId);

        Assert.Equal(InventoryErrors.ProductInactive("Producto 1"), result.Error);
        Assert.Empty(_inventory.Created);
    }

    // --- Read ---

    [Fact]
    public async Task GetById_WhenMovementExists_ReturnsTheDetail()
    {
        var detail = new StockMovementDetail(Guid.NewGuid(), 1, "Agua", null, StockMovementType.Entry, 5, 0, 5, null, "Ana López", DateTimeOffset.UnixEpoch);
        _inventory.StoredMovement = detail;

        var result = await _service.GetStockMovementByIdAsync(detail.Id);

        Assert.Equal(detail, result.Value);
    }

    [Fact]
    public async Task GetById_WhenMovementMissing_ReturnsNotFound()
    {
        var result = await _service.GetStockMovementByIdAsync(Guid.NewGuid());

        Assert.Equal(InventoryErrors.MovementNotFound, result.Error);
    }
}

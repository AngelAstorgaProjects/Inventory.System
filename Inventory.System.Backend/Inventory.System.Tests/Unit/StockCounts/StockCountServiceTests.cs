using Inventory.System.Application.Common.Errors;
using Inventory.System.Application.Common.Models.StockCountModels;
using Inventory.System.Application.Services;
using Inventory.System.Domain.Enums;
using Inventory.System.Infrastructure.Services;
using Inventory.System.Tests.Unit.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace Inventory.System.Tests.Unit.StockCounts;

public sealed class StockCountServiceTests
{
    private const int UserId = 9;

    private readonly FakeStockCountRepository _counts = new();
    private readonly FakeCashRepository _cash = new();
    private readonly FakeInventoryRepository _inventory = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly StockCountService _service;

    public StockCountServiceTests()
    {
        // The real InventoryService: resolving must reuse its adjustment rules
        var inventoryService = new InventoryService(_inventory, new FakeUserRepository(), _unitOfWork, new ExcelStockMovementReportBuilder(), NullLogger<InventoryService>.Instance);
        _service = new StockCountService(_counts, _cash, _inventory, inventoryService, _unitOfWork, NullLogger<StockCountService>.Instance);
    }

    private static RegisterStockCountCommand Count(params (int ProductId, int CountedStock)[] lines) =>
        new(lines.Select(line => new StockCountLine(line.ProductId, line.CountedStock)).ToList());

    private static ResolveStockCountCommand Resolution(params (int ProductId, int? ActualStock)[] lines) =>
        new(Guid.NewGuid(), lines.Select(line => new ResolutionLine(line.ProductId, line.ActualStock)).ToList(), " Merma ");

    // --- Register ---

    [Fact]
    public async Task Register_LocksTheRegisterBeforeCheckingTheShift_AndSavesTheLockedStockAsExpected()
    {
        _inventory.AddProduct(1, stock: 10);
        _inventory.AddProduct(2, stock: 4);

        var result = await _service.RegisterStockCountAsync(Count((1, 7), (2, 4)), UserId);

        Assert.True(result.IsSuccess);
        Assert.Equal(["lock-register", "get-open"], _cash.Calls);
        var count = Assert.Single(_counts.Created);
        Assert.Equal(UserId, count.UserId);
        Assert.Equal([(1, 10, 7), (2, 4, 4)], count.Items.Select(item => (item.ProductId, item.ExpectedStock, item.CountedStock)));
        Assert.Empty(_inventory.Writes);
    }

    [Fact]
    public async Task Register_WithAnOpenShift_ReturnsConflict_AndLocksNoProduct()
    {
        _inventory.AddProduct(1, stock: 10);
        _cash.OpenShift = FakeCashRepository.Detail(Guid.NewGuid());

        var result = await _service.RegisterStockCountAsync(Count((1, 7)), UserId);

        Assert.Equal(StockCountErrors.CashShiftOpen, result.Error);
        Assert.Empty(_inventory.Locked);
        Assert.Empty(_counts.Created);
    }

    [Fact]
    public async Task Register_WithAMissingOrInactiveProduct_Fails_AndSavesNothing()
    {
        _inventory.AddProduct(1, stock: 10);
        _inventory.AddProduct(2, stock: 4, isActive: false);

        var missing = await _service.RegisterStockCountAsync(Count((1, 7), (3, 1)), UserId);
        var inactive = await _service.RegisterStockCountAsync(Count((1, 7), (2, 4)), UserId);

        Assert.Equal(ProductErrors.ProductNotFound, missing.Error);
        Assert.Equal(StockCountErrors.ProductInactive("Producto 2"), inactive.Error);
        Assert.Empty(_counts.Created);
    }

    // --- Resolve ---

    [Fact]
    public async Task Resolve_WithAndWithoutAdjustment_LinksEachMovementToItsItem_InOneTransaction()
    {
        _inventory.AddProduct(1, stock: 10);
        _inventory.AddProduct(2, stock: 5);
        var without = _counts.AddItem(1, expected: 10, counted: 7);
        var with = _counts.AddItem(2, expected: 5, counted: 6);

        var result = await _service.ResolveStockCountAsync(Resolution((1, null), (2, 6)), UserId);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, _unitOfWork.Transactions);
        var movement = Assert.Single(_inventory.Created);
        Assert.Equal((StockMovementType.Resolution, 2, 5, 6, "Merma"), (movement.Type, movement.ProductId, movement.PreviousStock, movement.NewStock, movement.Reason));
        Assert.Equal((without.Id, UserId, "Merma", null), _counts.Resolved[0]);
        Assert.Equal(with.Id, _counts.Resolved[1].ItemId);
        Assert.NotNull(_counts.Resolved[1].MovementId);
    }

    [Fact]
    public async Task Resolve_WithAnInvalidLine_ReturnsItsError_AndWritesNothing()
    {
        _inventory.AddProduct(1, stock: 10);
        _counts.AddItem(1, expected: 10, counted: 7);
        _counts.AddItem(2, expected: 5, counted: 5);
        _counts.AddItem(3, expected: 5, counted: 4, resolvedAt: DateTimeOffset.UtcNow);

        var matching = await _service.ResolveStockCountAsync(Resolution((1, 7), (2, 4)), UserId);
        var resolved = await _service.ResolveStockCountAsync(Resolution((1, 7), (3, 4)), UserId);
        var notCounted = await _service.ResolveStockCountAsync(Resolution((1, 7), (4, 4)), UserId);

        Assert.Equal(StockCountErrors.NoPendingDifference("Producto 2"), matching.Error);
        Assert.Equal(StockCountErrors.NoPendingDifference("Producto 3"), resolved.Error);
        Assert.Equal(StockCountErrors.ProductNotCounted, notCounted.Error);
        Assert.Empty(_inventory.Writes);
        Assert.Empty(_counts.Resolved);
    }

    [Fact]
    public async Task Resolve_WhenTheAdjustmentIsRejected_ReturnsItsError_AndResolvesNothing()
    {
        _inventory.AddProduct(1, stock: 7);
        _counts.AddItem(1, expected: 10, counted: 7);

        var result = await _service.ResolveStockCountAsync(Resolution((1, 7)), UserId);

        Assert.Equal(InventoryErrors.AdjustmentWithoutChange("Producto 1"), result.Error);
        Assert.Empty(_counts.Resolved);
    }

    [Fact]
    public async Task Resolve_WhenTheItemChangedWithoutLock_Throws_SoTheAdjustmentIsRolledBack()
    {
        _inventory.AddProduct(1, stock: 10);
        _counts.AddItem(1, expected: 10, counted: 7);
        _counts.ItemChanged = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.ResolveStockCountAsync(Resolution((1, 7)), UserId));
    }

    [Fact]
    public async Task Resolve_AMissingCount_ReturnsNotFound()
    {
        _counts.Exists = false;

        var result = await _service.ResolveStockCountAsync(Resolution((1, null)), UserId);

        Assert.Equal(StockCountErrors.StockCountNotFound, result.Error);
    }
}

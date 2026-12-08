using Inventory.System.Application.Common.Errors;
using Inventory.System.Application.Common.Models.CashModels;
using Inventory.System.Application.Common.Models.SaleModels;
using Inventory.System.Application.Common.Results;
using Inventory.System.Application.Services;
using Inventory.System.Domain.Enums;
using Inventory.System.Tests.Unit.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace Inventory.System.Tests.Unit.Sales;

public sealed class SaleServiceTests
{
    private const int UserId = 4;

    private readonly FakeCashRepository _cash = new();
    private readonly FakeInventoryRepository _inventory;
    private readonly FakeSaleRepository _sales;
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakePushNotifier _notifier = new();
    private readonly SaleService _service;
    private readonly Guid _shiftId = Guid.NewGuid();

    public SaleServiceTests()
    {
        // One log for every repository, to check the order of locks and writes
        _inventory = new FakeInventoryRepository { Log = _cash.Calls };
        _sales = new FakeSaleRepository(_cash.Calls);
        _service = new SaleService(_sales, _cash, _inventory, _unitOfWork, _notifier, TimeProvider.System, NullLogger<SaleService>.Instance);

        _cash.OpenShift = FakeCashRepository.Detail(_shiftId);
        _cash.Shifts[_shiftId] = new LockedCashShift(9, 100m, false, 0m);
    }

    private Task<Result<RegisteredSale>> RegisterAsync(decimal expectedTotal, decimal amountReceived, params (int ProductId, int Quantity)[] lines) =>
        _service.RegisterSaleAsync(
            new RegisterSaleCommand(Guid.NewGuid(), lines.Select(line => new SaleLine(line.ProductId, line.Quantity)).ToList(), expectedTotal, amountReceived), UserId);

    private bool WroteAnything => _cash.Calls.Any(call => call is "sale" || call.StartsWith("item:") || call.StartsWith("stock:") || call.StartsWith("movement:"));

    [Fact]
    public async Task Register_LocksTheShiftThenTheProducts_ThenWritesSaleItemsAndMovements()
    {
        _inventory.AddProduct(1, 10, unitPrice: 12.5m);
        _inventory.AddProduct(2, 5, unitPrice: 3m);

        var result = await RegisterAsync(31m, 50m, (2, 2), (1, 2));

        Assert.True(result.IsSuccess);
        Assert.Equal(1, _unitOfWork.Transactions);
        Assert.Equal(
            ["get-open", "lock-shift", "lock-products", "sale", "item:2", "item:1", "stock:2", "movement:2", "stock:1", "movement:1"],
            _cash.Calls);
        Assert.Equal((_sales.SaleId, "V-00000001", 31m, 50m, 19m),
            (result.Value!.Id, result.Value.SaleNumber, result.Value.Total, result.Value.AmountReceived, result.Value.Change));
    }

    [Fact]
    public async Task Register_ChargesThePriceOfTheLockedRow_AndLinksTheMovementsToTheSale()
    {
        _inventory.AddProduct(1, 10, unitPrice: 7.25m);

        await RegisterAsync(14.5m, 20m, (1, 2));

        var sale = Assert.Single(_sales.Created);
        Assert.Equal((UserId, _shiftId), (sale.UserId, sale.CashShiftId));
        Assert.Equal(7.25m, Assert.Single(_sales.CreatedItems).Price);
        var movement = Assert.Single(_inventory.Created);
        Assert.Equal((StockMovementType.Sale, 10, 8, _sales.SaleId), (movement.Type, movement.PreviousStock, movement.NewStock, movement.SaleId));
    }

    [Fact]
    public async Task Register_WithoutAnOpenShift_ReturnsNoOpenShift_AndLocksNoProduct()
    {
        _cash.OpenShift = null;
        _inventory.AddProduct(1, 10);

        var result = await RegisterAsync(10m, 10m, (1, 1));

        Assert.Equal(SaleErrors.NoOpenShift, result.Error);
        Assert.Equal(["get-open"], _cash.Calls);
    }

    [Fact]
    public async Task Register_WhenTheShiftClosedWhileWaitingForTheLock_ReturnsNoOpenShift()
    {
        _cash.Shifts[_shiftId] = new LockedCashShift(9, 100m, true, 0m);
        _inventory.AddProduct(1, 10);

        var result = await RegisterAsync(10m, 10m, (1, 1));

        Assert.Equal(SaleErrors.NoOpenShift, result.Error);
        Assert.Equal(["get-open", "lock-shift"], _cash.Calls);
    }

    [Fact]
    public async Task Register_AMissingProduct_ReturnsProductNotFound_AndWritesNothing()
    {
        _inventory.AddProduct(1, 10);

        var result = await RegisterAsync(20m, 20m, (1, 1), (99, 1));

        Assert.Equal(ProductErrors.ProductNotFound, result.Error);
        Assert.False(WroteAnything);
    }

    [Fact]
    public async Task Register_AnInactiveProduct_ReturnsProductInactive_AndWritesNothing()
    {
        _inventory.AddProduct(1, 10, isActive: false);

        var result = await RegisterAsync(10m, 10m, (1, 1));

        Assert.Equal("sale.product_inactive", result.Error!.Code);
        Assert.False(WroteAnything);
    }

    [Fact]
    public async Task Register_MoreThanTheStock_ReturnsInsufficientStock_WithTheProduct_AndWritesNothing()
    {
        _inventory.AddProduct(1, 10);
        _inventory.AddProduct(2, 2);

        var result = await RegisterAsync(50m, 50m, (1, 2), (2, 3));

        Assert.Equal("sale.insufficient_stock", result.Error!.Code);
        Assert.Contains("Producto 2", result.Error.Message);
        Assert.False(WroteAnything);
    }

    [Fact]
    public async Task Register_AllTheStock_LeavesItAtZero()
    {
        _inventory.AddProduct(1, 3);

        var result = await RegisterAsync(30m, 30m, (1, 3));

        Assert.True(result.IsSuccess);
        Assert.Equal(0, Assert.Single(_inventory.Created).NewStock);
    }

    [Fact]
    public async Task Register_ThatLeavesProductsAtZero_NotifiesTheAdministratorsOnce()
    {
        _inventory.AddProduct(1, 2);
        _inventory.AddProduct(2, 5);
        _inventory.AddProduct(3, 1);

        await RegisterAsync(40m, 40m, (1, 2), (2, 1), (3, 1));

        var notification = Assert.Single(_notifier.Sent);
        Assert.Equal(("Productos agotados", "/productos"), (notification.Title, notification.Url));
        Assert.Equal("Producto 1, Producto 3 se quedaron sin existencias con la venta V-00000001.", notification.Body);
    }

    [Fact]
    public async Task Register_ThatLeavesOneProductAtZero_NamesIt()
    {
        _inventory.AddProduct(1, 1);

        await RegisterAsync(10m, 10m, (1, 1));

        Assert.Equal(("Producto agotado", "Producto 1 se quedó sin existencias con la venta V-00000001."),
            (Assert.Single(_notifier.Sent).Title, _notifier.Sent[0].Body));
    }

    [Fact]
    public async Task Register_ThatLeavesStock_OrThatFails_NotifiesNobody()
    {
        _inventory.AddProduct(1, 2);

        await RegisterAsync(10m, 10m, (1, 1));
        await RegisterAsync(20m, 19m, (1, 2));

        Assert.Empty(_notifier.Sent);
    }

    [Fact]
    public async Task Register_WhenThePriceChanged_ReturnsTotalChanged_AndWritesNothing()
    {
        _inventory.AddProduct(1, 10, unitPrice: 11m);

        var result = await RegisterAsync(10m, 20m, (1, 1));

        Assert.Equal(SaleErrors.TotalChanged, result.Error);
        Assert.False(WroteAnything);
    }

    [Fact]
    public async Task Register_WithAnAmountBelowTheTotal_ReturnsAmountReceivedTooLow_AndWritesNothing()
    {
        _inventory.AddProduct(1, 10, unitPrice: 10m);

        var result = await RegisterAsync(10m, 9.99m, (1, 1));

        Assert.Equal(SaleErrors.AmountReceivedTooLow, result.Error);
        Assert.False(WroteAnything);
    }

    [Fact]
    public async Task Register_WhenTheStockChangedWithoutALock_Throws_SoTheTransactionRollsBack()
    {
        _inventory.AddProduct(1, 10);
        _inventory.StockChanged = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => RegisterAsync(10m, 10m, (1, 1)));

        Assert.Empty(_inventory.Created);
    }

    // --- Sales made offline ---

    private Task<Result<RegisteredSale>> RegisterOfflineAsync(int currentUserId, params OfflineSaleLine[] lines) =>
        _service.RegisterOfflineSaleAsync(
            new RegisterOfflineSaleCommand(Guid.NewGuid(), _shiftId, UserId, DateTimeOffset.UtcNow, lines, 1000m), currentUserId, false);

    [Fact]
    public async Task RegisterOffline_LocksTheShiftThenTheProducts_EvenIfTheShiftClosed()
    {
        _cash.Shifts[_shiftId] = new LockedCashShift(9, 100m, true, 0m);
        _inventory.AddProduct(1, 10);

        var result = await RegisterOfflineAsync(UserId, new OfflineSaleLine(1, 1, 10m));

        Assert.True(result.IsSuccess);
        Assert.Equal(["lock-shift", "lock-products", "sale", "item:1", "stock:1", "movement:1"], _cash.Calls);
    }

    [Fact]
    public async Task RegisterOffline_OfAnotherSeller_WithoutBeingAdministrator_LocksNothing()
    {
        _inventory.AddProduct(1, 10);

        Assert.Equal(SaleErrors.NotSeller, (await RegisterOfflineAsync(99, new OfflineSaleLine(1, 1, 10m))).Error);
        Assert.Empty(_cash.Calls);
    }

    [Fact]
    public async Task RegisterOffline_NotifiesTheProductsItRanOutOf_NotTheOnesAlreadyOut()
    {
        _inventory.AddProduct(1, 1);
        _inventory.AddProduct(2, 0);
        _inventory.AddProduct(3, 5);

        await RegisterOfflineAsync(UserId, new OfflineSaleLine(1, 3, 10m), new OfflineSaleLine(2, 1, 10m), new OfflineSaleLine(3, 1, 10m));

        Assert.Equal("Producto 1 se quedó sin existencias con la venta V-00000001.", Assert.Single(_notifier.Sent).Body);
    }

    [Fact]
    public async Task GetById_WhenMissing_ReturnsSaleNotFound()
    {
        Assert.Equal(SaleErrors.SaleNotFound, (await _service.GetSaleByIdAsync(Guid.NewGuid())).Error);
    }
}

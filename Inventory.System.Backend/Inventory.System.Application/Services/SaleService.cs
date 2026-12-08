using Inventory.System.Application.Common.Errors;
using Inventory.System.Application.Common.Models.InventoryModels;
using Inventory.System.Application.Common.Models.NotificationModels;
using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Models.SaleModels;
using Inventory.System.Application.Common.Results;
using Inventory.System.Application.Interfaces.Notifications;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Application.Interfaces.Services;
using Inventory.System.Domain.Entities;
using Microsoft.Extensions.Logging;
using Inventory.System.Application.Common.Metrics;
namespace Inventory.System.Application.Services;

public class SaleService : ISaleService
{
    
    private readonly ISaleRepository _saleRepository;
    private readonly ICashRepository _cashRepository;
    private readonly IInventoryRepository _inventoryRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPushNotifier _pushNotifier;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<SaleService> _logger;

    public SaleService(
        ISaleRepository saleRepository,
        ICashRepository cashRepository,
        IInventoryRepository inventoryRepository,
        IUnitOfWork unitOfWork,
        IPushNotifier pushNotifier,
        TimeProvider timeProvider,
        ILogger<SaleService> logger)
    {
        _saleRepository = saleRepository;
        _cashRepository = cashRepository;
        _inventoryRepository = inventoryRepository;
        _unitOfWork = unitOfWork;
        _pushNotifier = pushNotifier;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<Result<RegisteredSale>> RegisterSaleAsync(RegisterSaleCommand command, int currentUserId)
    {
        Result<RegisteredSale> result = null!;
        var soldOut = new List<string>();
        var replayed = false;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // Lock order (ADR-024): the shift first, then the products in id order
            var shiftId = await LockOpenShiftAsync();

            // Before any other check: a sale already registered is fine even if its shift closed or its stock ran out since.
            // After the lock: the first request with this id may have been saving it
            if (await FindRegisteredAsync(command.Id, currentUserId, command.ExpectedTotal, command.Lines) is { } registered)
            {
                result = registered;
                replayed = true;
                return;
            }

            if (shiftId is null)
            {
                _logger.LogWarning("Sale not registered by user {UserId}: there is no open cash shift", currentUserId);
                result = Result<RegisteredSale>.Failure(SaleErrors.NoOpenShift);
                return;
            }

            var productIds = command.Lines.Select(line => line.ProductId).ToList();
            var products = (await _inventoryRepository.LockProductsStockAsync(productIds)).ToDictionary(product => product.Id);

            var error = Validate(command.Lines, products);
            if (error is not null)
            {
                result = Result<RegisteredSale>.Failure(error);
                return;
            }

            // The price is the one of the locked row, never one sent by the client
            var items = command.Lines.Select(line => new SaleItem(line.ProductId, line.Quantity, products[line.ProductId].UnitPrice)).ToList();
            var total = Sale.TotalOf(items);
            if (total != command.ExpectedTotal)
            {
                _logger.LogWarning("Sale not registered by user {UserId}: the total is {Total}, not the expected {ExpectedTotal}",
                    currentUserId, total, command.ExpectedTotal);
                result = Result<RegisteredSale>.Failure(SaleErrors.TotalChanged);
                return;
            }

            if (command.AmountReceived < total)
            {
                _logger.LogWarning("Sale not registered by user {UserId}: the amount received does not cover the total", currentUserId);
                result = Result<RegisteredSale>.Failure(SaleErrors.AmountReceivedTooLow);
                return;
            }

            // Built before the first write, so an invalid sale fails before it touches anything
            var sale = new Sale(command.Id, currentUserId, shiftId.Value, items, command.AmountReceived);

            result = Result<RegisteredSale>.Success(await SaveAsync(sale, products, soldOut));
        });

        SaleMetrics.Record(!result.IsSuccess ? result.Error!.Code : replayed ? "replayed" : "registered");

        if (result.IsSuccess && !replayed)
        {
            _logger.LogInformation("Sale {SaleId} of {LineCount} products registered by user {UserId}",
                result.Value!.Id, command.Lines.Count, currentUserId);

            await NotifySoldOutAsync(soldOut, result.Value.SaleNumber);
        }

        return result;
    }

    public async Task<Result<RegisteredSale>> RegisterOfflineSaleAsync(RegisterOfflineSaleCommand command, int currentUserId, bool isAdministrator)
    {
        // An administrator can send the sale of a seller who cannot sign in anymore
        if (command.SellerUserId != currentUserId && !isAdministrator)
        {
            _logger.LogWarning("User {UserId} cannot send offline sale {SaleId} of user {SellerUserId}", currentUserId, command.Id, command.SellerUserId);
            SaleMetrics.Record(SaleErrors.NotSeller.Code);
            return Result<RegisteredSale>.Failure(SaleErrors.NotSeller);
        }

        Result<RegisteredSale> result = null!;
        var soldOut = new List<string>();
        var replayed = false;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // Same lock order as an online sale. The shift can be closed: the cash of the sale was in its drawer
            if (await _cashRepository.LockCashShiftAsync(command.CashShiftId) is null)
            {
                _logger.LogWarning("Cash shift {CashShiftId} not found for offline sale {SaleId}", command.CashShiftId, command.Id);
                result = Result<RegisteredSale>.Failure(CashErrors.ShiftNotFound);
                return;
            }

            var lines = command.Lines.Select(line => new SaleLine(line.ProductId, line.Quantity)).ToList();
            var total = command.Lines.Sum(line => line.Quantity * line.UnitPrice);
            if (await FindRegisteredAsync(command.Id, command.SellerUserId, total, lines) is { } registered)
            {
                result = registered;
                replayed = true;
                return;
            }

            if (command.AmountReceived < total)
            {
                _logger.LogWarning("Offline sale {SaleId} not registered: the amount received does not cover the total", command.Id);
                result = Result<RegisteredSale>.Failure(SaleErrors.AmountReceivedTooLow);
                return;
            }

            // Read after the lock, so a closing in progress is already saved
            var shift = (await _cashRepository.GetCashShiftByIdAsync(command.CashShiftId))!;
            var products = (await _inventoryRepository.LockProductsStockAsync(lines.Select(line => line.ProductId).ToList()))
                .ToDictionary(product => product.Id);
            if (lines.FirstOrDefault(line => !products.ContainsKey(line.ProductId)) is { } missing)
            {
                _logger.LogWarning("Product {ProductId} not found for offline sale {SaleId}", missing.ProductId, command.Id);
                result = Result<RegisteredSale>.Failure(ProductErrors.ProductNotFound);
                return;
            }

            // The sale was already charged: the price, the status and the stock of now do not refuse it, they are only marked
            var (soldAt, adjusted) = OfflineSaleInfo.FitToShift(command.SoldAt, shift.OpenedAt, shift.ClosedAt, _timeProvider.GetUtcNow());
            var items = command.Lines
                .Select(line => new SaleItem(line.ProductId, line.Quantity, line.UnitPrice, products[line.ProductId].UnitPrice)).ToList();
            var sale = new Sale(command.Id, command.SellerUserId, command.CashShiftId, items, command.AmountReceived,
                new OfflineSaleInfo(soldAt, adjusted, products.Values.Any(product => !product.IsActive)));

            result = Result<RegisteredSale>.Success(await SaveAsync(sale, products, soldOut));
        });

        SaleMetrics.Record(!result.IsSuccess ? result.Error!.Code : replayed ? "replayed" : "registered_offline");

        if (result.IsSuccess && !replayed)
        {
            _logger.LogInformation("Offline sale {SaleId} of user {SellerUserId} registered by user {UserId}",
                command.Id, command.SellerUserId, currentUserId);
            await NotifySoldOutAsync(soldOut, result.Value!.SaleNumber);
        }

        return result;
    }

    public async Task<Result<SaleDetail>> GetSaleByIdAsync(Guid id)
    {
        var sale = await _saleRepository.GetSaleByIdAsync(id);

        if (sale is null)
        {
            _logger.LogWarning("Sale {SaleId} not found", id);
            return Result<SaleDetail>.Failure(SaleErrors.SaleNotFound);
        }

        return Result<SaleDetail>.Success(sale);
    }

    public Task<PaginationResult<SaleListItem>> GetPaginatedSalesAsync(SalePaginationFilters filters, CancellationToken ct) =>
        _saleRepository.GetPaginatedSalesAsync(filters, ct);

    // Writes the sale, its items and its movements. Call with the shift and the products locked; adds to soldOut the products it ran out of
    private async Task<RegisteredSale> SaveAsync(Sale sale, IReadOnlyDictionary<int, LockedProductStock> products, List<string> soldOut)
    {
        var created = await _saleRepository.CreateSaleAsync(sale);
        foreach (var item in sale.Items)
        {
            await _saleRepository.CreateSaleItemAsync(created.Id, item);
        }

        foreach (var item in sale.Items)
        {
            var movement = StockMovement.Sale(item.ProductId, sale.UserId, created.Id, products[item.ProductId].StockQuantity, item.Quantity);
            if (!await _inventoryRepository.UpdateProductStockAsync(movement))
            {
                // Throwing rolls back the transaction, including the sale and the items already saved
                throw new InvalidOperationException($"Stock of product {movement.ProductId} changed while it was locked.");
            }

            await _inventoryRepository.CreateStockMovementAsync(movement);
            // Not when it was already out of stock: the administrators know
            if (movement is { PreviousStock: > 0, NewStock: <= 0 })
            {
                soldOut.Add(products[item.ProductId].Name);
            }
        }

        return new RegisteredSale(created.Id, created.SaleNumber, sale.Total, sale.AmountReceived, sale.Change);
    }

    // After the commit: the notification never holds the locks, and a failed one never undoes the sale
    private async Task NotifySoldOutAsync(IReadOnlyList<string> soldOut, string saleNumber)
    {
        if (soldOut.Count > 0)
        {
            await _pushNotifier.NotifyAdministratorsAsync(SoldOutNotification(soldOut, saleNumber));
        }
    }

    private static PushNotification SoldOutNotification(IReadOnlyList<string> productNames, string saleNumber) =>
        productNames.Count == 1
            ? new PushNotification("Producto agotado", $"{productNames[0]} se quedó sin existencias con la venta {saleNumber}.", "/productos")
            : new PushNotification("Productos agotados",
                $"{string.Join(", ", productNames)} se quedaron sin existencias con la venta {saleNumber}.", "/productos");

    // Null when no sale has this id. The sale itself when it is the same one sent again, and an error when it is another one
    private async Task<Result<RegisteredSale>?> FindRegisteredAsync(Guid id, int sellerId, decimal total, IReadOnlyList<SaleLine> lines)
    {
        var sale = await _saleRepository.GetSaleByIdAsync(id);
        if (sale is null)
        {
            return null;
        }

        var sameLines = sale.Items.Count == lines.Count
            && sale.Items.Select(item => new SaleLine(item.ProductId, item.Quantity)).ToHashSet().SetEquals(lines);
        if (sale.UserId != sellerId || sale.Total != total || !sameLines)
        {
            _logger.LogWarning("Sale {SaleId} sent again by user {UserId} with other data", id, sellerId);
            return Result<RegisteredSale>.Failure(SaleErrors.IdAlreadyUsed);
        }

        _logger.LogInformation("Sale {SaleId} was already registered: the first one is returned", id);
        return Result<RegisteredSale>.Success(new RegisteredSale(sale.Id, sale.SaleNumber, sale.Total, sale.AmountReceived, sale.Change));
    }

    // The id of the open shift, locked until the transaction ends; null when there is none
    private async Task<Guid?> LockOpenShiftAsync()
    {
        var open = await _cashRepository.GetOpenCashShiftAsync();
        if (open is null)
        {
            return null;
        }

        // It may have been closed while this waited for the lock (ADR-023)
        var locked = await _cashRepository.LockCashShiftAsync(open.Id);
        return locked is { IsClosed: false } ? open.Id : null;
    }

    // The error of the first product that is missing, inactive or without enough stock
    private Error? Validate(IReadOnlyList<SaleLine> lines, IReadOnlyDictionary<int, LockedProductStock> products)
    {
        foreach (var line in lines)
        {
            if (!products.TryGetValue(line.ProductId, out var product))
            {
                _logger.LogWarning("Product {ProductId} not found for a sale", line.ProductId);
                return ProductErrors.ProductNotFound;
            }

            if (!product.IsActive)
            {
                _logger.LogWarning("Product {ProductId} is inactive: sale not registered", line.ProductId);
                return SaleErrors.ProductInactive(product.Name);
            }

            if (product.StockQuantity < line.Quantity)
            {
                _logger.LogWarning("Product {ProductId} has {Stock} units, {Quantity} requested: sale not registered",
                    line.ProductId, product.StockQuantity, line.Quantity);
                return SaleErrors.InsufficientStock(product.Name, product.StockQuantity);
            }
        }

        return null;
    }
}

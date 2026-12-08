using Inventory.System.Application.Common.Errors;
using Inventory.System.Application.Common.Models.InventoryModels;
using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Models.StockCountModels;
using Inventory.System.Application.Common.Results;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Application.Interfaces.Services;
using Inventory.System.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Inventory.System.Application.Services;

public class StockCountService : IStockCountService
{
    private readonly IStockCountRepository _stockCountRepository;
    private readonly ICashRepository _cashRepository;
    private readonly IInventoryRepository _inventoryRepository;
    private readonly IInventoryService _inventoryService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<StockCountService> _logger;

    public StockCountService(
        IStockCountRepository stockCountRepository,
        ICashRepository cashRepository,
        IInventoryRepository inventoryRepository,
        IInventoryService inventoryService,
        IUnitOfWork unitOfWork,
        ILogger<StockCountService> logger)
    {
        _stockCountRepository = stockCountRepository;
        _cashRepository = cashRepository;
        _inventoryRepository = inventoryRepository;
        _inventoryService = inventoryService;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<Guid>> RegisterStockCountAsync(RegisterStockCountCommand command, int currentUserId)
    {
        Result<Guid> result = null!;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // The register lock keeps a shift from opening until the count is saved. Lock order (ADR-024): register, then products.
            await _cashRepository.LockCashRegisterAsync();
            if (await _cashRepository.GetOpenCashShiftAsync() is { } open)
            {
                _logger.LogWarning("Stock count not registered by user {UserId}: shift {CashShiftId} is open", currentUserId, open.Id);
                result = Result<Guid>.Failure(StockCountErrors.CashShiftOpen);
                return;
            }

            var productIds = command.Lines.Select(line => line.ProductId).ToList();
            var products = (await _inventoryRepository.LockProductsStockAsync(productIds)).ToDictionary(product => product.Id);

            var error = Validate(productIds, products);
            if (error is not null)
            {
                result = Result<Guid>.Failure(error);
                return;
            }

            // The expected stock is the one of the locked row, never one sent by the client
            var stockCount = new StockCount(currentUserId, command.Lines
                .Select(line => new StockCountItem(line.ProductId, products[line.ProductId].StockQuantity, line.CountedStock))
                .ToList());

            result = Result<Guid>.Success(await _stockCountRepository.CreateStockCountAsync(stockCount));
        });

        if (result.IsSuccess)
        {
            _logger.LogInformation("Stock count {StockCountId} of {LineCount} products registered by user {UserId}",
                result.Value, command.Lines.Count, currentUserId);
        }

        return result;
    }

    public async Task<Result> ResolveStockCountAsync(ResolveStockCountCommand command, int currentUserId)
    {
        Result result = null!;
        await _unitOfWork.ExecuteInTransactionAsync(async () => result = await ResolveInTransactionAsync(command, currentUserId));

        if (result.IsSuccess)
        {
            _logger.LogInformation("{LineCount} differences of stock count {StockCountId} resolved by user {UserId}",
                command.Lines.Count, command.StockCountId, currentUserId);
        }

        return result;
    }

    public async Task<Result<StockCountDetail>> GetStockCountByIdAsync(Guid id)
    {
        var stockCount = await _stockCountRepository.GetStockCountByIdAsync(id);

        if (stockCount is null)
        {
            _logger.LogWarning("Stock count {StockCountId} not found", id);
            return Result<StockCountDetail>.Failure(StockCountErrors.StockCountNotFound);
        }

        return Result<StockCountDetail>.Success(stockCount);
    }

    public Task<PaginationResult<StockCountListItem>> GetPaginatedStockCountsAsync(StockCountPaginationFilters filters, CancellationToken ct) =>
        _stockCountRepository.GetPaginatedStockCountsAsync(filters, ct);

    private async Task<Result> ResolveInTransactionAsync(ResolveStockCountCommand command, int currentUserId)
    {
        if (!await _stockCountRepository.LockStockCountAsync(command.StockCountId))
        {
            _logger.LogWarning("Stock count {StockCountId} not found", command.StockCountId);
            return Result.Failure(StockCountErrors.StockCountNotFound);
        }

        // Read after the lock, so a difference another user just resolved is already seen as resolved
        var items = (await _stockCountRepository.GetStockCountItemsAsync(command.StockCountId)).ToDictionary(item => item.ProductId);
        foreach (var line in command.Lines)
        {
            if (!items.TryGetValue(line.ProductId, out var item))
            {
                _logger.LogWarning("Product {ProductId} is not in stock count {StockCountId}", line.ProductId, command.StockCountId);
                return Result.Failure(StockCountErrors.ProductNotCounted);
            }

            if (item.Difference == 0 || item.ResolvedAt is not null)
            {
                _logger.LogWarning("Product {ProductId} has no pending difference in stock count {StockCountId}", line.ProductId, command.StockCountId);
                return Result.Failure(StockCountErrors.NoPendingDifference(item.ProductName));
            }
        }

        var reason = command.Reason.Trim();
        var movementIds = new Dictionary<int, Guid>();
        var adjustments = command.Lines
            .Where(line => line.ActualStock is not null)
            .Select(line => new AdjustmentLine(line.ProductId, line.ActualStock!.Value))
            .ToList();
        if (adjustments.Count > 0)
        {
            var adjusted = await _inventoryService.AdjustStockInTransactionAsync(
                new AdjustStockCommand(adjustments, reason, IsResolution: true), currentUserId);
            if (!adjusted.IsSuccess)
            {
                return Result.Failure(adjusted.Error!);
            }

            movementIds = adjustments.Zip(adjusted.Value!).ToDictionary(pair => pair.First.ProductId, pair => pair.Second);
        }

        foreach (var line in command.Lines)
        {
            Guid? movementId = movementIds.TryGetValue(line.ProductId, out var id) ? id : null;
            if (!await _stockCountRepository.ResolveStockCountItemAsync(items[line.ProductId].Id, currentUserId, reason, movementId))
            {
                // Throwing rolls back the transaction, including the adjustments already saved
                throw new InvalidOperationException($"Product {line.ProductId} of count {command.StockCountId} changed while it was locked.");
            }
        }

        return Result.Success();
    }

    // The error of the first product that is missing or inactive
    private Error? Validate(IReadOnlyList<int> productIds, IReadOnlyDictionary<int, LockedProductStock> products)
    {
        foreach (var productId in productIds)
        {
            if (!products.TryGetValue(productId, out var product))
            {
                _logger.LogWarning("Product {ProductId} not found for a stock count", productId);
                return ProductErrors.ProductNotFound;
            }

            if (!product.IsActive)
            {
                _logger.LogWarning("Product {ProductId} is inactive: stock count not registered", productId);
                return StockCountErrors.ProductInactive(product.Name);
            }
        }

        return null;
    }
}

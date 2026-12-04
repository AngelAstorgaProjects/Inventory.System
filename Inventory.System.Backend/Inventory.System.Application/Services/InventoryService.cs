using Inventory.System.Application.Common.Errors;
using Inventory.System.Application.Common.Models.InventoryModels;
using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Results;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Application.Interfaces.Services;
using Inventory.System.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Inventory.System.Application.Services;

public class InventoryService : IInventoryService
{
    private readonly IInventoryRepository _inventoryRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<InventoryService> _logger;

    public InventoryService(
        IInventoryRepository inventoryRepository,
        IUnitOfWork unitOfWork,
        ILogger<InventoryService> logger)
    {
        _inventoryRepository = inventoryRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<StockMovementDetail>> GetStockMovementByIdAsync(Guid id)
    {
        var movement = await _inventoryRepository.GetStockMovementByIdAsync(id);

        if (movement is null)
        {
            _logger.LogWarning("Stock movement {StockMovementId} not found", id);
            return Result<StockMovementDetail>.Failure(InventoryErrors.MovementNotFound);
        }

        return Result<StockMovementDetail>.Success(movement);
    }

    public Task<PaginationResult<StockMovementListItem>> GetPaginatedStockMovementsAsync(StockMovementPaginationFilters filters, CancellationToken ct) =>
        _inventoryRepository.GetPaginatedStockMovementsAsync(filters, ct);

    public async Task<Result<IReadOnlyList<Guid>>> RegisterEntryAsync(RegisterEntryCommand command, int currentUserId)
    {
        var productIds = command.Lines.Select(line => line.ProductId).ToList();

        Result<IReadOnlyList<Guid>> result = null!;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var (error, stocks) = await LockActiveProductsAsync(productIds);
            if (error is not null)
            {
                result = Result<IReadOnlyList<Guid>>.Failure(error);
                return;
            }

            // Every line is built before the first write, so an invalid one fails the entry before it touches the stock
            var movements = command.Lines
                .Select(line => StockMovement.Entry(line.ProductId, currentUserId, stocks[line.ProductId], line.Quantity, command.Reason))
                .ToList();

            var movementIds = new List<Guid>(movements.Count);
            foreach (var movement in movements)
            {
                movementIds.Add(await SaveMovementAsync(movement));
            }

            result = Result<IReadOnlyList<Guid>>.Success(movementIds);
        });

        if (result.IsSuccess)
        {
            _logger.LogInformation("Entry of {LineCount} products registered by user {UserId}", productIds.Count, currentUserId);
        }

        return result;
    }

    public async Task<Result<Guid>> AdjustStockAsync(AdjustStockCommand command, int currentUserId)
    {
        Result<Guid> result = null!;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var (error, stocks) = await LockActiveProductsAsync([command.ProductId]);
            if (error is not null)
            {
                result = Result<Guid>.Failure(error);
                return;
            }

            var previousStock = stocks[command.ProductId];
            if (previousStock == command.ActualStock)
            {
                _logger.LogWarning("Product {ProductId} not adjusted: the actual stock equals the recorded one", command.ProductId);
                result = Result<Guid>.Failure(InventoryErrors.AdjustmentWithoutChange);
                return;
            }

            var movement = StockMovement.Adjustment(command.ProductId, currentUserId, previousStock, command.ActualStock, command.Reason);
            result = Result<Guid>.Success(await SaveMovementAsync(movement));
        });

        if (result.IsSuccess)
        {
            _logger.LogInformation("Stock of product {ProductId} adjusted by user {UserId}", command.ProductId, currentUserId);
        }

        return result;
    }

    private async Task<Guid> SaveMovementAsync(StockMovement movement)
    {
        if (!await _inventoryRepository.UpdateProductStockAsync(movement))
        {
            // Throwing rolls back the transaction, including the lines already saved
            throw new InvalidOperationException($"Stock of product {movement.ProductId} changed while it was locked.");
        }

        return await _inventoryRepository.CreateStockMovementAsync(movement);
    }

    // Product id → current stock, or the error of the first product that is missing or inactive
    private async Task<(Error? Error, IReadOnlyDictionary<int, int> Stocks)> LockActiveProductsAsync(IReadOnlyCollection<int> productIds)
    {
        var products = (await _inventoryRepository.LockProductsStockAsync(productIds)).ToDictionary(product => product.Id);

        foreach (var productId in productIds)
        {
            if (!products.TryGetValue(productId, out var product))
            {
                _logger.LogWarning("Product {ProductId} not found for a stock change", productId);
                return (ProductErrors.ProductNotFound, new Dictionary<int, int>());
            }

            if (!product.IsActive)
            {
                _logger.LogWarning("Product {ProductId} is inactive: stock not changed", productId);
                return (InventoryErrors.ProductInactive, new Dictionary<int, int>());
            }
        }

        return (null, products.ToDictionary(pair => pair.Key, pair => pair.Value.StockQuantity));
    }
}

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
            var (error, products) = await LockActiveProductsAsync(productIds);
            if (error is not null)
            {
                result = Result<IReadOnlyList<Guid>>.Failure(error);
                return;
            }

            // Every line is built before the first write, so an invalid one fails the entry before it touches the stock
            var movements = command.Lines
                .Select(line => StockMovement.Entry(line.ProductId, currentUserId, products[line.ProductId].StockQuantity, line.Quantity, command.Reason))
                .ToList();

            result = Result<IReadOnlyList<Guid>>.Success(await SaveMovementsAsync(movements));
        });

        if (result.IsSuccess)
        {
            _logger.LogInformation("Entry of {LineCount} products registered by user {UserId}", productIds.Count, currentUserId);
        }

        return result;
    }

    public async Task<Result<IReadOnlyList<Guid>>> AdjustStockAsync(AdjustStockCommand command, int currentUserId)
    {
        Result<IReadOnlyList<Guid>> result = null!;
        await _unitOfWork.ExecuteInTransactionAsync(async () => result = await AdjustStockInTransactionAsync(command, currentUserId));

        if (result.IsSuccess)
        {
            _logger.LogInformation("Stock of {LineCount} products adjusted by user {UserId}", command.Lines.Count, currentUserId);
        }

        return result;
    }

    public async Task<Result<IReadOnlyList<Guid>>> AdjustStockInTransactionAsync(AdjustStockCommand command, int currentUserId)
    {
        var (error, products) = await LockActiveProductsAsync(command.Lines.Select(line => line.ProductId).ToList());
        if (error is not null)
        {
            return Result<IReadOnlyList<Guid>>.Failure(error);
        }

        var unchanged = command.Lines.FirstOrDefault(line => products[line.ProductId].StockQuantity == line.ActualStock);
        if (unchanged is not null)
        {
            _logger.LogWarning("Product {ProductId} not adjusted: the actual stock equals the recorded one", unchanged.ProductId);
            return Result<IReadOnlyList<Guid>>.Failure(InventoryErrors.AdjustmentWithoutChange(products[unchanged.ProductId].Name));
        }

        var movements = command.Lines
            .Select(line => StockMovement.Adjustment(
                line.ProductId, currentUserId, products[line.ProductId].StockQuantity, line.ActualStock, command.Reason, command.IsResolution))
            .ToList();

        return Result<IReadOnlyList<Guid>>.Success(await SaveMovementsAsync(movements));
    }

    private async Task<IReadOnlyList<Guid>> SaveMovementsAsync(IReadOnlyCollection<StockMovement> movements)
    {
        var movementIds = new List<Guid>(movements.Count);
        foreach (var movement in movements)
        {
            movementIds.Add(await SaveMovementAsync(movement));
        }

        return movementIds;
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

    // Product id → locked product, or the error of the first product that is missing or inactive
    private async Task<(Error? Error, IReadOnlyDictionary<int, LockedProductStock> Products)> LockActiveProductsAsync(IReadOnlyCollection<int> productIds)
    {
        var products = (await _inventoryRepository.LockProductsStockAsync(productIds)).ToDictionary(product => product.Id);

        foreach (var productId in productIds)
        {
            if (!products.TryGetValue(productId, out var product))
            {
                _logger.LogWarning("Product {ProductId} not found for a stock change", productId);
                return (ProductErrors.ProductNotFound, products);
            }

            if (!product.IsActive)
            {
                _logger.LogWarning("Product {ProductId} is inactive: stock not changed", productId);
                return (InventoryErrors.ProductInactive(product.Name), products);
            }
        }

        return (null, products);
    }
}

using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Models.StockCountModels;
using Inventory.System.Domain.Entities;

namespace Inventory.System.Application.Interfaces.Persistence;

public interface IStockCountRepository
{
    // Saves the count and its items. Call inside IUnitOfWork.ExecuteInTransactionAsync.
    Task<Guid> CreateStockCountAsync(StockCount stockCount);

    // Call inside IUnitOfWork.ExecuteInTransactionAsync: the row stays locked until it ends. False when it does not exist.
    Task<bool> LockStockCountAsync(Guid id);

    Task<StockCountDetail?> GetStockCountByIdAsync(Guid id);

    Task<IReadOnlyList<StockCountDetailItem>> GetStockCountItemsAsync(Guid stockCountId);

    // False when the item has no pending difference or the movement is not an adjustment of its product
    Task<bool> ResolveStockCountItemAsync(Guid itemId, int resolvedBy, string reason, Guid? stockMovementId);

    Task<PaginationResult<StockCountListItem>> GetPaginatedStockCountsAsync(StockCountPaginationFilters filters, CancellationToken ct);
}

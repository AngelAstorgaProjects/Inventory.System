using Inventory.System.Application.Common.Models.InventoryModels;
using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Domain.Entities;

namespace Inventory.System.Application.Interfaces.Persistence;

public interface IInventoryRepository
{
    // Call inside IUnitOfWork.ExecuteInTransactionAsync: the locks last until it ends. Missing ids are left out.
    Task<IReadOnlyList<LockedProductStock>> LockProductsStockAsync(IReadOnlyCollection<int> productIds);

    // False when the stock is no longer PreviousStock: the row was not locked first
    Task<bool> UpdateProductStockAsync(StockMovement movement);

    Task<Guid> CreateStockMovementAsync(StockMovement movement);

    Task<StockMovementDetail?> GetStockMovementByIdAsync(Guid id);

    Task<PaginationResult<StockMovementListItem>> GetPaginatedStockMovementsAsync(StockMovementPaginationFilters filters, CancellationToken ct);

    // Newest first, at most limit rows
    Task<IReadOnlyList<StockMovementReportRow>> GetStockMovementsReportAsync(StockMovementReportFilters filters, int limit, CancellationToken ct);
}

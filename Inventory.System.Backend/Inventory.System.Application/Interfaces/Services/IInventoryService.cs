using Inventory.System.Application.Common.Models.InventoryModels;
using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Results;

namespace Inventory.System.Application.Interfaces.Services;

public interface IInventoryService
{
    Task<Result<StockMovementDetail>> GetStockMovementByIdAsync(Guid id);

    Task<PaginationResult<StockMovementListItem>> GetPaginatedStockMovementsAsync(StockMovementPaginationFilters filters, CancellationToken ct);

    // One movement per line, in the order of the lines
    Task<Result<IReadOnlyList<Guid>>> RegisterEntryAsync(RegisterEntryCommand command, int currentUserId);

    // One movement per line, in the order of the lines
    Task<Result<IReadOnlyList<Guid>>> AdjustStockAsync(AdjustStockCommand command, int currentUserId);

    // AdjustStockAsync for a caller that already has a transaction open. A failure means nothing was written.
    Task<Result<IReadOnlyList<Guid>>> AdjustStockInTransactionAsync(AdjustStockCommand command, int currentUserId);
}

using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Models.StockCountModels;
using Inventory.System.Application.Common.Results;

namespace Inventory.System.Application.Interfaces.Services;

public interface IStockCountService
{
    Task<Result<Guid>> RegisterStockCountAsync(RegisterStockCountCommand command, int currentUserId);

    Task<Result> ResolveStockCountAsync(ResolveStockCountCommand command, int currentUserId);

    Task<Result<StockCountDetail>> GetStockCountByIdAsync(Guid id);

    Task<PaginationResult<StockCountListItem>> GetPaginatedStockCountsAsync(StockCountPaginationFilters filters, CancellationToken ct);
}

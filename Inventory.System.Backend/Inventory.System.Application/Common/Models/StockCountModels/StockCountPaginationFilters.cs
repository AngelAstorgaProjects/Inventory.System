using Inventory.System.Application.Common.Models.PaginationModels;

namespace Inventory.System.Application.Common.Models.StockCountModels;

public class StockCountPaginationFilters : PaginationFilters
{
    public bool? HasPending { get; init; }

    public DateTimeOffset? From { get; init; }

    public DateTimeOffset? To { get; init; }
}

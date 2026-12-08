using System.ComponentModel;
using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Domain.Enums;

namespace Inventory.System.Application.Common.Models.InventoryModels;

public class StockMovementPaginationFilters : PaginationFilters
{
    public int? ProductId { get; init; }

    public StockMovementType? Type { get; init; }

    public DateTimeOffset? From { get; init; }

    public DateTimeOffset? To { get; init; }

    public StockMovementOrderBy? OrderBy { get; init; }

    public ListSortDirection? OrderDirection { get; init; }
}

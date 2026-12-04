using System.ComponentModel;
using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Models.PaginationModels;

namespace Inventory.System.Application.Common.Models.SaleModels;

public class SalePaginationFilters : PaginationFilters
{
    public int? UserId { get; init; }

    public DateTimeOffset? From { get; init; }

    public DateTimeOffset? To { get; init; }

    public SaleOrderBy? OrderBy { get; init; }

    public ListSortDirection? OrderDirection { get; init; }
}

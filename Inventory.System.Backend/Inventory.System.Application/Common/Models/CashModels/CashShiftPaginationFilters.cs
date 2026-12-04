using System.ComponentModel;
using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Models.PaginationModels;

namespace Inventory.System.Application.Common.Models.CashModels;

public class CashShiftPaginationFilters : PaginationFilters
{
    public CashShiftStatus? Status { get; init; }

    public DateTimeOffset? From { get; init; }

    public DateTimeOffset? To { get; init; }

    public CashShiftOrderBy? OrderBy { get; init; }

    public ListSortDirection? OrderDirection { get; init; }
}

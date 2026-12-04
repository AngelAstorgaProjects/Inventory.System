using System.ComponentModel;
using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Models.PaginationModels;

namespace Inventory.System.Application.Common.Models.ProductModels;

public class ProductPaginationFilters : PaginationFilters
{
    public bool? IsActive { get; init; }

    public ProductOrderBy? OrderBy { get; init; }

    public ListSortDirection? OrderDirection { get; init; }
}

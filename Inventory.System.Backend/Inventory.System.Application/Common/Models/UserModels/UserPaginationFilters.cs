using System.ComponentModel;
using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Domain.Enums;

namespace Inventory.System.Application.Common.Models.UserModels;

public class UserPaginationFilters : PaginationFilters
{
    public UserRole? Role { get; init; }

    public bool? IsActive { get; init; }

    public UserOrderBy? OrderBy { get; init; }

    public ListSortDirection? OrderDirection { get; init; }
}

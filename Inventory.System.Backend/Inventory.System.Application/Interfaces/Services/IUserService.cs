using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Models.UserModels;
using Inventory.System.Application.Common.Results;

namespace Inventory.System.Application.Interfaces.Services;

public interface IUserService
{
    Task<Result<UserDetail>> GetUserByIdAsync(int id);

    Task<PaginationResult<UserListItem>> GetPaginatedUsersAsync(UserPaginationFilters filters, CancellationToken ct);

    Task<Result<int>> CreateUserAsync(SaveUserCommand command);

    Task<Result> UpdateUserAsync(int id, SaveUserCommand command, int currentUserId);

    Task<Result> SetUserIsActiveAsync(int id, bool isActive, int currentUserId);
}

using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Models.AuthModels;
using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Models.UserModels;
using Inventory.System.Domain.Entities;

namespace Inventory.System.Application.Interfaces.Persistence;

public interface IUserRepository
{
    Task<UserCredentials?> GetUserByUsernameAsync(string username);

    Task<UserDetail?> GetUserByIdAsync(int id);

    Task<PaginationResult<UserListItem>> GetPaginatedUsersAsync(UserPaginationFilters filters, CancellationToken ct);

    // UserId is set only when Result is Saved
    Task<(SaveUserResult Result, int UserId)> CreateUserAsync(User user);

    Task<SaveUserResult> UpdateUserAsync(User user);

    Task<bool> SetUserIsActiveAsync(int id, bool isActive);
}

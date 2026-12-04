using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Models.AuthModels;
using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Models.UserModels;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Domain.Entities;

namespace Inventory.System.Tests.Unit.Fakes;

// Stands in for the database. Each test sets the situation (the user is missing, the username is taken)
// and the fake answers what the real SQL functions would answer in that situation.
public sealed class FakeUserRepository(params UserCredentials[] credentials) : IUserRepository
{
    public const int NewUserId = 7;

    public bool UserExists { get; set; } = true;
    public SaveUserResult? Conflict { get; set; }
    public UserDetail? StoredUser { get; set; }

    public List<User> Created { get; } = [];
    public List<User> Updated { get; } = [];
    public List<(int Id, bool IsActive)> StatusChanges { get; } = [];

    public Task<UserCredentials?> GetUserByUsernameAsync(string username) =>
        Task.FromResult(credentials.SingleOrDefault(u => u.Username == username));

    public Task<UserDetail?> GetUserByIdAsync(int id) => Task.FromResult(StoredUser);

    // Listing has no logic in the service; the integration tests cover it
    public Task<PaginationResult<UserListItem>> GetPaginatedUsersAsync(UserPaginationFilters filters, CancellationToken ct) =>
        throw new NotSupportedException();

    public Task<(SaveUserResult Result, int UserId)> CreateUserAsync(User user)
    {
        Created.Add(user);
        return Task.FromResult(Conflict is { } conflict ? (conflict, 0) : (SaveUserResult.Saved, NewUserId));
    }

    public Task<SaveUserResult> UpdateUserAsync(User user)
    {
        Updated.Add(user);
        return Task.FromResult(!UserExists ? SaveUserResult.NotFound : Conflict ?? SaveUserResult.Saved);
    }

    public Task<bool> SetUserIsActiveAsync(int id, bool isActive)
    {
        StatusChanges.Add((id, isActive));
        return Task.FromResult(UserExists);
    }
}

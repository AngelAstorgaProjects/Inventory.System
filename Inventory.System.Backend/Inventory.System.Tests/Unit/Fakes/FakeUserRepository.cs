using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Domain.Entities;

namespace Inventory.System.Tests.Unit.Fakes;

public sealed class FakeUserRepository(params User[] users) : IUserRepository
{
    public Task<User?> GetUserByUsernameAsync(string username) =>
        Task.FromResult(users.SingleOrDefault(u => u.Username == username));
}

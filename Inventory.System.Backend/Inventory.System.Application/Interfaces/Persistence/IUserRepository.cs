using Inventory.System.Domain.Entities;

namespace Inventory.System.Application.Interfaces.Persistence;

public interface IUserRepository
{
    Task<User?> GetUserByUsernameAsync(string username);
}

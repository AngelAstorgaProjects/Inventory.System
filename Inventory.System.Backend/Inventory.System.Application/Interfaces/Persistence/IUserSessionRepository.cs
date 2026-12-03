using Inventory.System.Application.Common.Models.AuthModels;

namespace Inventory.System.Application.Interfaces.Persistence;

public interface IUserSessionRepository
{
    Task CreateUserSessionAsync(int userId, string refreshTokenHash, DateTimeOffset expiresAt);

    Task<RotatedSession?> RotateUserSessionAsync(string currentHash, string newHash);

    Task RevokeUserSessionAsync(string refreshTokenHash);
}

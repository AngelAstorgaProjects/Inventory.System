using Inventory.System.Application.Common.Models.AuthModels;
using Inventory.System.Application.Interfaces.Persistence;

namespace Inventory.System.Tests.Unit.Fakes;

// Records what the service asked for; RotationResult is what the database would answer.
public sealed class FakeUserSessionRepository : IUserSessionRepository
{
    public List<(int UserId, string Hash, DateTimeOffset ExpiresAt)> Created { get; } = [];
    public List<(string CurrentHash, string NewHash)> Rotations { get; } = [];
    public List<string> Revoked { get; } = [];
    public RotatedSession? RotationResult { get; set; }

    public Task CreateUserSessionAsync(int userId, string refreshTokenHash, DateTimeOffset expiresAt)
    {
        Created.Add((userId, refreshTokenHash, expiresAt));
        return Task.CompletedTask;
    }

    public Task<RotatedSession?> RotateUserSessionAsync(string currentHash, string newHash)
    {
        Rotations.Add((currentHash, newHash));
        return Task.FromResult(RotationResult);
    }

    public Task RevokeUserSessionAsync(string refreshTokenHash)
    {
        Revoked.Add(refreshTokenHash);
        return Task.CompletedTask;
    }
}

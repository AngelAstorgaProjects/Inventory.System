using Inventory.System.Application.Common.Models.AuthModels;
using Inventory.System.Application.Common.Results;

namespace Inventory.System.Application.Interfaces.Services;

public interface IAuthService
{
    Task<Result<LoginResult>> LoginAsync(string username, string password);
    Task LogoutAsync(string refreshToken);
    Task<Result<RefreshResult>> RefreshTokenAsync(string refreshToken);
}

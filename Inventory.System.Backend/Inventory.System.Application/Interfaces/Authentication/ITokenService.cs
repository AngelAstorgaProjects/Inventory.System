using Inventory.System.Domain.Enums;

namespace Inventory.System.Application.Interfaces.Authentication;
public interface ITokenService
{
    public string GenerateToken(int userId, UserRole role);
    public string GenerateRefreshToken();
    public string HashRefreshToken(string refreshToken);
}
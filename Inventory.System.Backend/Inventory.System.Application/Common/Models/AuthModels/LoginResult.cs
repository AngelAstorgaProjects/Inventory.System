using Inventory.System.Domain.Enums;

namespace Inventory.System.Application.Common.Models.AuthModels;

// RefreshToken and its expiry go to the HttpOnly cookie, never to the JSON body.
public record LoginResult(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt,
    int UserId,
    string Name,
    string LastName,
    UserRole Role
    );

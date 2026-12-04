using System.ComponentModel.DataAnnotations;

namespace Inventory.System.Api.Contracts.Auth;

public record LoginRequest(
    [Required, MaxLength(50)] string Username,
    [Required, MaxLength(128)] string Password);

public record AuthResponse(string AccessToken, int UserId, string Name, string LastName, string Role);

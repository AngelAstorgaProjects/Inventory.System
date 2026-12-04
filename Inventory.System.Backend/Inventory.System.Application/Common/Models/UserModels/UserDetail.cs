using Inventory.System.Domain.Enums;

namespace Inventory.System.Application.Common.Models.UserModels;

public record UserDetail(
    int Id,
    string Username,
    string Name,
    string LastName,
    string Email,
    UserRole Role,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

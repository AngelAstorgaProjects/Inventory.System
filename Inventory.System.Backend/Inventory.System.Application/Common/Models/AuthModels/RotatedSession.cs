using Inventory.System.Domain.Enums;

namespace Inventory.System.Application.Common.Models.AuthModels;

public record RotatedSession(int UserId, string Name, string LastName, UserRole Role, DateTimeOffset ExpiresAt);

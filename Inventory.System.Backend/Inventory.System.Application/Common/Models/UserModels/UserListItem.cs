using Inventory.System.Domain.Enums;

namespace Inventory.System.Application.Common.Models.UserModels;

public record UserListItem(int Id, string Username, string Name, string LastName, string Email, UserRole Role, bool IsActive);

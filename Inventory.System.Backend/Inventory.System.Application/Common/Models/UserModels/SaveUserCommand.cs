using Inventory.System.Domain.Enums;

namespace Inventory.System.Application.Common.Models.UserModels;

// Password is required on create; on update null keeps the current one
public record SaveUserCommand(string Username, string Name, string LastName, string Email, UserRole Role, string? Password);

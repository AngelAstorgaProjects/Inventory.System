using Inventory.System.Domain.Enums;

namespace Inventory.System.Application.Common.Models.AuthModels;

// What login reads to check a password. Carries the hash: never log or return it.
public record UserCredentials(int Id, string Username, string Name, string LastName, string PasswordHash, UserRole Role, bool IsActive);

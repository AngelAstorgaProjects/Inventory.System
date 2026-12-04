using Inventory.System.Domain.Enums;

namespace Inventory.System.Domain.Entities;
public class User(
    int id,
    string username,
    string name,
    string lastName,
    string passwordHash,
    UserRole role,
    bool isActive)
{
    public int Id { get; } = id;
    public string Username { get; } = username;
    public string Name { get; } = name;
    public string LastName { get; } = lastName;
    public string PasswordHash { get; } = passwordHash;
    public UserRole Role { get; } = role;
    public bool IsActive { get; } = isActive;
}

using System.ComponentModel.DataAnnotations;
using Inventory.System.Domain.Enums;

namespace Inventory.System.Domain.Entities;

public class User
{
    public const int UsernameMaxLength = 50;
    public const int NameMaxLength = 100;
    public const int LastNameMaxLength = 100;
    public const int EmailMaxLength = 100;
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 128;

    // Same check as the API contract, so a value the API accepts never fails here
    private static readonly EmailAddressAttribute EmailFormat = new();

    public int Id { get; }
    public string Username { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    // Null on an update that keeps the current password
    public string? PasswordHash { get; private set; }
    public UserRole Role { get; private set; }

    public User(string username, string name, string lastName, string email, UserRole role, string passwordHash)
        : this(0, username, name, lastName, email, role, passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("Password hash is required for a new user.", nameof(passwordHash));
    }

    public User(int id, string username, string name, string lastName, string email, UserRole role, string? passwordHash)
    {
        Id = id;
        SetUsername(username);
        SetName(name);
        SetLastName(lastName);
        SetEmail(email);
        SetRole(role);
        SetPasswordHash(passwordHash);
    }

    public void SetUsername(string username)
    {
        Username = RequiredText(username, UsernameMaxLength, nameof(username));
    }

    public void SetName(string name)
    {
        Name = RequiredText(name, NameMaxLength, nameof(name));
    }

    public void SetLastName(string lastName)
    {
        LastName = RequiredText(lastName, LastNameMaxLength, nameof(lastName));
    }

    public void SetEmail(string email)
    {
        var trimmed = RequiredText(email, EmailMaxLength, nameof(email));
        if (!EmailFormat.IsValid(trimmed))
            throw new ArgumentException("Email format is invalid.", nameof(email));

        Email = trimmed;
    }

    public void SetRole(UserRole role)
    {
        if (!Enum.IsDefined(role))
            throw new ArgumentOutOfRangeException(nameof(role), "Role is not valid.");

        Role = role;
    }

    public void SetPasswordHash(string? passwordHash)
    {
        if (passwordHash is not null && string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("Password hash cannot be blank.", nameof(passwordHash));

        PasswordHash = passwordHash;
    }

    private static string RequiredText(string value, int maxLength, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Value is required.", paramName);

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new ArgumentException($"Value cannot exceed {maxLength} characters.", paramName);

        return trimmed;
    }
}

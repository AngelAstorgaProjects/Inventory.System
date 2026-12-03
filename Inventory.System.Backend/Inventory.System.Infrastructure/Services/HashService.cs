using BCrypt.Net;
using Inventory.System.Application.Interfaces.Authentication;

namespace Inventory.System.Infrastructure.Services;

public class HashService : IHashService
{
    public string HashPassword(string password)
    {
        return BCrypt.Net.BCrypt.EnhancedHashPassword(password, workFactor: 12);
    }

    public bool VerifyPassword(string password, string hashedPassword)
    {
        try
        {
            if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(hashedPassword))
            {
                return false;
            }
            bool isValid = BCrypt.Net.BCrypt.EnhancedVerify(password, hashedPassword);
            return isValid;
        }
        catch (SaltParseException)
        {
            return false;
        }

    }
}
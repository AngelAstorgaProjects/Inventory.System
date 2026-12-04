namespace Inventory.System.Application.Interfaces.Authentication;
public interface IHashService
{
    public string HashPassword(string password);
    public bool VerifyPassword(string password, string hashedPassword);
}
using Inventory.System.Domain.Entities;
using Inventory.System.Domain.Enums;
using Npgsql;
using Inventory.System.Application.Interfaces.Persistence;
namespace Inventory.System.Infrastructure.Persistence.Repositories;

public class UserRepository : IUserRepository
{
    private readonly DbSession _dbSession;

    public UserRepository(DbSession dbSession)
    {
        _dbSession = dbSession;
    }

    public async Task<User?> GetUserByUsernameAsync(string username)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT * FROM get_user_by_username(@username)", connection);
        command.Parameters.AddWithValue("username", username);
        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new User(
            reader.GetInt32(reader.GetOrdinal("id")),
            reader.GetString(reader.GetOrdinal("username")),
            reader.GetString(reader.GetOrdinal("name")),
            reader.GetString(reader.GetOrdinal("last_name")),
            reader.GetString(reader.GetOrdinal("password_hash")),
            (UserRole)reader.GetInt16(reader.GetOrdinal("role")),
            reader.GetBoolean(reader.GetOrdinal("is_active"))
        );
    }
}

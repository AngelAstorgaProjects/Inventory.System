using Inventory.System.Application.Common.Models.AuthModels;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Domain.Enums;
using Npgsql;

namespace Inventory.System.Infrastructure.Persistence.Repositories;

public class UserSessionRepository : IUserSessionRepository
{
    private readonly DbSession _dbSession;

    public UserSessionRepository(DbSession dbSession)
    {
        _dbSession = dbSession;
    }

    public async Task<RotatedSession?> RotateUserSessionAsync(string currentHash, string newHash)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT * FROM rotate_user_session(@current_hash, @new_hash)", connection);
        command.Parameters.AddWithValue("current_hash", currentHash);
        command.Parameters.AddWithValue("new_hash", newHash);
        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new RotatedSession(
            reader.GetInt32(reader.GetOrdinal("user_id")),
            reader.GetString(reader.GetOrdinal("name")),
            reader.GetString(reader.GetOrdinal("last_name")),
            (UserRole)reader.GetInt16(reader.GetOrdinal("role")),
            reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("expires_at"))
        );
    }

    public async Task CreateUserSessionAsync(int userId, string refreshTokenHash, DateTimeOffset expiresAt)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT create_user_session(@user_id, @refresh_token_hash, @expires_at)", connection);
        command.Parameters.AddWithValue("user_id", userId);
        command.Parameters.AddWithValue("refresh_token_hash", refreshTokenHash);
        command.Parameters.AddWithValue("expires_at", expiresAt);
        await command.ExecuteNonQueryAsync();
    }

    public async Task RevokeUserSessionAsync(string refreshTokenHash)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT revoke_user_session_by_token(@refresh_token_hash)", connection);
        command.Parameters.AddWithValue("refresh_token_hash", refreshTokenHash);
        await command.ExecuteNonQueryAsync();
    }
}

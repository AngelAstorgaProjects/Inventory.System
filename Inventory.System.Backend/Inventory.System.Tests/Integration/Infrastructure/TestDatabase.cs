using Inventory.System.Application.Interfaces.Authentication;
using Npgsql;

namespace Inventory.System.Tests.Integration.Infrastructure;

public sealed record TestUser(int Id, string Username, string Password);

public sealed class TestDatabase(NpgsqlDataSource dataSource, IHashService hashService)
{
    private const string Password = "Prueba123!";

    private readonly List<int> _userIds = [];

    public async Task<TestUser> CreateUserAsync(bool isActive = true)
    {
        var username = "t" + Guid.NewGuid().ToString("N")[..20];

        var id = (int)(await ScalarAsync(
            "INSERT INTO users (username, name, last_name, role, email, password_hash, is_active) " +
            "VALUES ($1, 'Test', 'User', 1, $2, $3, $4) RETURNING id",
            username, username + "@example.com", hashService.HashPassword(Password), isActive))!;

        _userIds.Add(id);
        return new TestUser(id, username, Password);
    }

    public async Task<object?> ScalarAsync(string sql, params object[] args)
    {
        await using var command = Command(sql, args);
        return await command.ExecuteScalarAsync();
    }

    public async Task ExecuteAsync(string sql, params object[] args)
    {
        await using var command = Command(sql, args);
        await command.ExecuteNonQueryAsync();
    }

    // Removes only what this instance created.
    public async Task CleanUpAsync()
    {
        foreach (var id in _userIds)
        {
            await ExecuteAsync("DELETE FROM user_sessions WHERE user_id = $1", id);
            await ExecuteAsync("DELETE FROM users WHERE id = $1", id);
        }
    }

    private NpgsqlCommand Command(string sql, object[] args)
    {
        var command = dataSource.CreateCommand(sql);
        foreach (var arg in args)
        {
            command.Parameters.Add(new NpgsqlParameter { Value = arg });
        }

        return command;
    }
}

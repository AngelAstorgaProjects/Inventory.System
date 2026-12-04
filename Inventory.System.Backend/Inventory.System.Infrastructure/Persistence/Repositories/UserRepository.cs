using System.ComponentModel;
using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Models.AuthModels;
using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Models.UserModels;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Domain.Entities;
using Inventory.System.Domain.Enums;
using Inventory.System.Infrastructure.Persistence.Helpers;
using Npgsql;

namespace Inventory.System.Infrastructure.Persistence.Repositories;

public class UserRepository : IUserRepository
{
    // Names of the UNIQUE constraints on the users table (ADR-015)
    private const string UsernameConstraint = "users_username_key";
    private const string EmailConstraint = "users_email_key";

    private readonly DbSession _dbSession;

    public UserRepository(DbSession dbSession)
    {
        _dbSession = dbSession;
    }

    public async Task<UserCredentials?> GetUserByUsernameAsync(string username)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT * FROM get_user_by_username(@username)", connection);
        command.Parameters.AddWithValue("username", username);
        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new UserCredentials(
            reader.GetInt32(reader.GetOrdinal("id")),
            reader.GetString(reader.GetOrdinal("username")),
            reader.GetString(reader.GetOrdinal("name")),
            reader.GetString(reader.GetOrdinal("last_name")),
            reader.GetString(reader.GetOrdinal("password_hash")),
            (UserRole)reader.GetInt16(reader.GetOrdinal("role")),
            reader.GetBoolean(reader.GetOrdinal("is_active"))
        );
    }

    public async Task<UserDetail?> GetUserByIdAsync(int id)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT * FROM get_user_by_id(@id)", connection);
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new UserDetail(
            reader.GetInt32(reader.GetOrdinal("id")),
            reader.GetString(reader.GetOrdinal("username")),
            reader.GetString(reader.GetOrdinal("name")),
            reader.GetString(reader.GetOrdinal("last_name")),
            reader.GetString(reader.GetOrdinal("email")),
            (UserRole)reader.GetInt16(reader.GetOrdinal("role")),
            reader.GetBoolean(reader.GetOrdinal("is_active")),
            reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("created_at")),
            reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("updated_at"))
        );
    }

    public async Task<(SaveUserResult Result, int UserId)> CreateUserAsync(User user)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT create_user(@username, @name, @last_name, @email, @role, @password_hash)", connection);
        command.Parameters.AddWithValue("username", user.Username);
        command.Parameters.AddWithValue("name", user.Name);
        command.Parameters.AddWithValue("last_name", user.LastName);
        command.Parameters.AddWithValue("email", user.Email);
        command.Parameters.AddWithValue("role", (short)user.Role);
        command.Parameters.AddWithValue("password_hash", user.PasswordHash!);

        try
        {
            return (SaveUserResult.Saved, (int)(await command.ExecuteScalarAsync())!);
        }
        catch (PostgresException ex) when (ToConflict(ex) is { } conflict)
        {
            return (conflict, 0);
        }
    }

    public async Task<SaveUserResult> UpdateUserAsync(User user)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT update_user(@id, @username, @name, @last_name, @email, @role, @password_hash)", connection);
        command.Parameters.AddWithValue("id", user.Id);
        command.Parameters.AddWithValue("username", user.Username);
        command.Parameters.AddWithValue("name", user.Name);
        command.Parameters.AddWithValue("last_name", user.LastName);
        command.Parameters.AddWithValue("email", user.Email);
        command.Parameters.AddWithValue("role", (short)user.Role);
        command.Parameters.AddWithValue("password_hash", (object?)user.PasswordHash ?? DBNull.Value);

        try
        {
            var updated = (bool)(await command.ExecuteScalarAsync())!;
            return updated ? SaveUserResult.Saved : SaveUserResult.NotFound;
        }
        catch (PostgresException ex) when (ToConflict(ex) is { } conflict)
        {
            return conflict;
        }
    }

    public async Task<bool> SetUserIsActiveAsync(int id, bool isActive)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT set_user_is_active(@id, @is_active)", connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("is_active", isActive);
        return (bool)(await command.ExecuteScalarAsync())!;
    }

    public async Task<PaginationResult<UserListItem>> GetPaginatedUsersAsync(UserPaginationFilters filters, CancellationToken ct)
    {
        var connection = await _dbSession.GetConnectionAsync(ct);
        await using var command = new NpgsqlCommand(
            "SELECT * FROM get_paginated_users(@page, @page_size, @search, @role, @is_active, @order_by, @order_direction)", connection);
        command.Parameters.AddWithValue("page", filters.Page);
        command.Parameters.AddWithValue("page_size", filters.PageSize);
        command.Parameters.AddWithValue("search", (object?)SqlHelper.EscapeLike(filters.Search) ?? DBNull.Value);
        command.Parameters.AddWithValue("role", (object?)(short?)filters.Role ?? DBNull.Value);
        command.Parameters.AddWithValue("is_active", (object?)filters.IsActive ?? DBNull.Value);
        command.Parameters.AddWithValue("order_by", (object?)filters.OrderBy?.ToString() ?? DBNull.Value);
        command.Parameters.AddWithValue("order_direction", (filters.OrderDirection ?? ListSortDirection.Ascending).ToString());
        await using var reader = await command.ExecuteReaderAsync(ct);

        var items = new List<UserListItem>();
        var total = 0;
        while (await reader.ReadAsync(ct))
        {
            total = (int)reader.GetInt64(reader.GetOrdinal("total_count"));
            items.Add(new UserListItem(
                reader.GetInt32(reader.GetOrdinal("id")),
                reader.GetString(reader.GetOrdinal("username")),
                reader.GetString(reader.GetOrdinal("name")),
                reader.GetString(reader.GetOrdinal("last_name")),
                reader.GetString(reader.GetOrdinal("email")),
                (UserRole)reader.GetInt16(reader.GetOrdinal("role")),
                reader.GetBoolean(reader.GetOrdinal("is_active"))
            ));
        }

        return new PaginationResult<UserListItem>(items, filters.Page, filters.PageSize, total);
    }

    // The table has two UNIQUE constraints, so the constraint name tells which field is taken
    private static SaveUserResult? ToConflict(PostgresException ex) =>
        ex.SqlState != PostgresErrorCodes.UniqueViolation ? null : ex.ConstraintName switch
        {
            UsernameConstraint => SaveUserResult.UsernameConflict,
            EmailConstraint => SaveUserResult.EmailConflict,
            _ => null
        };
}

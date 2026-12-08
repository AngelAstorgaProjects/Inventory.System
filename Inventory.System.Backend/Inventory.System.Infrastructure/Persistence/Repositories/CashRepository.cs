using System.ComponentModel;
using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Models.CashModels;
using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Domain.Entities;
using Npgsql;

namespace Inventory.System.Infrastructure.Persistence.Repositories;

public class CashRepository : ICashRepository
{
    private readonly DbSession _dbSession;

    public CashRepository(DbSession dbSession)
    {
        _dbSession = dbSession;
    }

    public async Task LockCashRegisterAsync()
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT lock_cash_register()", connection, _dbSession.Transaction);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<CashShiftDetail?> GetOpenCashShiftAsync()
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT * FROM get_open_cash_shift()", connection, _dbSession.Transaction);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadCashShift(reader) : null;
    }

    public async Task<Guid> CreateCashShiftAsync(CashShift shift)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT create_cash_shift(@opened_by_user_id, @opening_balance)", connection, _dbSession.Transaction);
        command.Parameters.AddWithValue("opened_by_user_id", shift.OpenedByUserId);
        command.Parameters.AddWithValue("opening_balance", shift.OpeningBalance);
        return (Guid)(await command.ExecuteScalarAsync())!;
    }

    public async Task<LockedCashShift?> LockCashShiftAsync(Guid id)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT * FROM lock_cash_shift(@id)", connection, _dbSession.Transaction);
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new LockedCashShift(
            reader.GetInt32(reader.GetOrdinal("opened_by_user_id")),
            reader.GetDecimal(reader.GetOrdinal("opening_balance")),
            reader.GetBoolean(reader.GetOrdinal("is_closed")),
            reader.GetDecimal(reader.GetOrdinal("cash_sales_total"))
        );
    }

    public async Task<Guid?> CreateCashClosingAsync(CashClosing closing)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT create_cash_closing(@cash_shift_id, @user_id, @counted_cash)", connection, _dbSession.Transaction);
        command.Parameters.AddWithValue("cash_shift_id", closing.CashShiftId);
        command.Parameters.AddWithValue("user_id", closing.UserId);
        command.Parameters.AddWithValue("counted_cash", closing.CountedCash);

        try
        {
            return (Guid)(await command.ExecuteScalarAsync())!;
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return null;
        }
    }

    public async Task<CashShiftDetail?> GetCashShiftByIdAsync(Guid id)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT * FROM get_cash_shift_by_id(@id)", connection);
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadCashShift(reader) : null;
    }

    public async Task<PaginationResult<CashShiftDetail>> GetPaginatedCashShiftsAsync(CashShiftPaginationFilters filters, CancellationToken ct)
    {
        var connection = await _dbSession.GetConnectionAsync(ct);
        await using var command = new NpgsqlCommand(
            "SELECT * FROM get_paginated_cash_shifts(@page, @page_size, @is_closed, @from, @to, @order_by, @order_direction)",
            connection);
        command.Parameters.AddWithValue("page", filters.Page);
        command.Parameters.AddWithValue("page_size", filters.PageSize);
        command.Parameters.Add(new NpgsqlParameter<bool?>("is_closed", filters.Status is null ? null : filters.Status == CashShiftStatus.Closed));
        command.Parameters.Add(new NpgsqlParameter<DateTimeOffset?>("from", filters.From));
        command.Parameters.Add(new NpgsqlParameter<DateTimeOffset?>("to", filters.To));
        command.Parameters.AddWithValue("order_by", (object?)filters.OrderBy?.ToString() ?? DBNull.Value);
        command.Parameters.AddWithValue("order_direction", (filters.OrderDirection ?? ListSortDirection.Ascending).ToString());
        await using var reader = await command.ExecuteReaderAsync(ct);

        var items = new List<CashShiftDetail>();
        var total = 0;
        while (await reader.ReadAsync(ct))
        {
            total = (int)reader.GetInt64(reader.GetOrdinal("total_count"));
            items.Add(ReadCashShift(reader));
        }

        return new PaginationResult<CashShiftDetail>(items, filters.Page, filters.PageSize, total);
    }

    public async Task<IReadOnlyList<CashCutProduct>> GetCashCutAsync(CashCutFilters filters, CancellationToken ct)
    {
        var connection = await _dbSession.GetConnectionAsync(ct);
        await using var command = new NpgsqlCommand("SELECT * FROM get_cash_cut(@cash_shift_id, @from, @to)", connection);
        command.Parameters.Add(new NpgsqlParameter<Guid?>("cash_shift_id", filters.CashShiftId));
        command.Parameters.Add(new NpgsqlParameter<DateTimeOffset?>("from", filters.From));
        command.Parameters.Add(new NpgsqlParameter<DateTimeOffset?>("to", filters.To));
        await using var reader = await command.ExecuteReaderAsync(ct);

        var products = new List<CashCutProduct>();
        while (await reader.ReadAsync(ct))
        {
            products.Add(new CashCutProduct(
                reader.GetInt32(reader.GetOrdinal("product_id")),
                reader.GetString(reader.GetOrdinal("product_name")),
                reader.GetInt64(reader.GetOrdinal("quantity")),
                reader.GetDecimal(reader.GetOrdinal("amount"))
            ));
        }

        return products;
    }

    private static CashShiftDetail ReadCashShift(NpgsqlDataReader reader)
    {
        var countedCash = reader.GetOrdinal("counted_cash");
        var closedBy = reader.GetOrdinal("closed_by_full_name");
        var closedAt = reader.GetOrdinal("closed_at");
        return new CashShiftDetail(
            reader.GetGuid(reader.GetOrdinal("id")),
            reader.GetInt32(reader.GetOrdinal("opened_by_user_id")),
            reader.GetString(reader.GetOrdinal("opened_by_full_name")),
            reader.GetDecimal(reader.GetOrdinal("opening_balance")),
            reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("opened_at")),
            (int)reader.GetInt64(reader.GetOrdinal("sales_count")),
            reader.GetDecimal(reader.GetOrdinal("cash_sales_total")),
            reader.IsDBNull(countedCash) ? null : reader.GetDecimal(countedCash),
            reader.IsDBNull(closedBy) ? null : reader.GetString(closedBy),
            reader.IsDBNull(closedAt) ? null : reader.GetFieldValue<DateTimeOffset>(closedAt),
            (int)reader.GetInt64(reader.GetOrdinal("late_sales_count")),
            reader.GetDecimal(reader.GetOrdinal("late_sales_total"))
        );
    }
}

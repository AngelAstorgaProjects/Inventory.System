using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Models.StockCountModels;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Domain.Entities;
using Inventory.System.Infrastructure.Persistence.Helpers;
using Npgsql;

namespace Inventory.System.Infrastructure.Persistence.Repositories;

public class StockCountRepository : IStockCountRepository
{
    private readonly DbSession _dbSession;

    public StockCountRepository(DbSession dbSession)
    {
        _dbSession = dbSession;
    }

    public async Task<Guid> CreateStockCountAsync(StockCount stockCount)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT create_stock_count(@user_id)", connection, _dbSession.Transaction);
        command.Parameters.AddWithValue("user_id", stockCount.UserId);
        var id = (Guid)(await command.ExecuteScalarAsync())!;

        // One round trip for all the items: a count can have thousands
        await using var batch = new NpgsqlBatch(connection, _dbSession.Transaction);
        foreach (var item in stockCount.Items)
        {
            var itemCommand = new NpgsqlBatchCommand(
                "SELECT create_stock_count_item(@stock_count_id, @product_id, @expected_stock, @counted_stock)");
            itemCommand.Parameters.AddWithValue("stock_count_id", id);
            itemCommand.Parameters.AddWithValue("product_id", item.ProductId);
            itemCommand.Parameters.AddWithValue("expected_stock", item.ExpectedStock);
            itemCommand.Parameters.AddWithValue("counted_stock", item.CountedStock);
            batch.BatchCommands.Add(itemCommand);
        }
        await batch.ExecuteNonQueryAsync();

        return id;
    }

    public async Task<bool> LockStockCountAsync(Guid id)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT lock_stock_count(@id)", connection, _dbSession.Transaction);
        command.Parameters.AddWithValue("id", id);
        return (bool)(await command.ExecuteScalarAsync())!;
    }

    public async Task<StockCountDetail?> GetStockCountByIdAsync(Guid id)
    {
        var items = await GetStockCountItemsAsync(id);

        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT * FROM get_stock_count_by_id(@id)", connection);
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new StockCountDetail(
            reader.GetGuid(reader.GetOrdinal("id")),
            reader.GetString(reader.GetOrdinal("user_full_name")),
            reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("created_at")),
            items
        );
    }

    public async Task<IReadOnlyList<StockCountDetailItem>> GetStockCountItemsAsync(Guid stockCountId)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT * FROM get_stock_count_items_by_stock_count_id(@stock_count_id)", connection, _dbSession.Transaction);
        command.Parameters.AddWithValue("stock_count_id", stockCountId);
        await using var reader = await command.ExecuteReaderAsync();

        var items = new List<StockCountDetailItem>();
        while (await reader.ReadAsync())
        {
            var resolvedAt = reader.GetOrdinal("resolved_at");
            var resolvedBy = reader.GetOrdinal("resolved_by_full_name");
            var reason = reader.GetOrdinal("resolution_reason");
            var movementId = reader.GetOrdinal("stock_movement_id");
            items.Add(new StockCountDetailItem(
                reader.GetGuid(reader.GetOrdinal("id")),
                reader.GetInt32(reader.GetOrdinal("product_id")),
                reader.GetString(reader.GetOrdinal("product_name")),
                reader.GetInt32(reader.GetOrdinal("expected_stock")),
                reader.GetInt32(reader.GetOrdinal("counted_stock")),
                reader.GetInt32(reader.GetOrdinal("difference")),
                reader.GetInt32(reader.GetOrdinal("current_stock")),
                reader.IsDBNull(resolvedAt) ? null : reader.GetFieldValue<DateTimeOffset>(resolvedAt),
                reader.IsDBNull(resolvedBy) ? null : reader.GetString(resolvedBy),
                reader.IsDBNull(reason) ? null : reader.GetString(reason),
                reader.IsDBNull(movementId) ? null : reader.GetGuid(movementId)
            ));
        }

        return items;
    }

    public async Task<bool> ResolveStockCountItemAsync(Guid itemId, int resolvedBy, string reason, Guid? stockMovementId)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT resolve_stock_count_item(@item_id, @resolved_by, @reason, @stock_movement_id)", connection, _dbSession.Transaction);
        command.Parameters.AddWithValue("item_id", itemId);
        command.Parameters.AddWithValue("resolved_by", resolvedBy);
        command.Parameters.AddWithValue("reason", reason);
        command.Parameters.Add(new NpgsqlParameter<Guid?>("stock_movement_id", stockMovementId));
        return (bool)(await command.ExecuteScalarAsync())!;
    }

    public async Task<PaginationResult<StockCountListItem>> GetPaginatedStockCountsAsync(StockCountPaginationFilters filters, CancellationToken ct)
    {
        var connection = await _dbSession.GetConnectionAsync(ct);
        await using var command = new NpgsqlCommand(
            "SELECT * FROM get_paginated_stock_counts(@page, @page_size, @search, @has_pending, @from, @to)", connection);
        command.Parameters.AddWithValue("page", filters.Page);
        command.Parameters.AddWithValue("page_size", filters.PageSize);
        command.Parameters.AddWithValue("search", (object?)SqlHelper.EscapeLike(filters.Search) ?? DBNull.Value);
        command.Parameters.Add(new NpgsqlParameter<bool?>("has_pending", filters.HasPending));
        command.Parameters.Add(new NpgsqlParameter<DateTimeOffset?>("from", filters.From));
        command.Parameters.Add(new NpgsqlParameter<DateTimeOffset?>("to", filters.To));
        await using var reader = await command.ExecuteReaderAsync(ct);

        var items = new List<StockCountListItem>();
        var total = 0;
        while (await reader.ReadAsync(ct))
        {
            total = (int)reader.GetInt64(reader.GetOrdinal("total_count"));
            items.Add(new StockCountListItem(
                reader.GetGuid(reader.GetOrdinal("id")),
                reader.GetString(reader.GetOrdinal("user_full_name")),
                reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("created_at")),
                (int)reader.GetInt64(reader.GetOrdinal("products_count")),
                (int)reader.GetInt64(reader.GetOrdinal("differences_count")),
                (int)reader.GetInt64(reader.GetOrdinal("pending_count"))
            ));
        }

        return new PaginationResult<StockCountListItem>(items, filters.Page, filters.PageSize, total);
    }
}

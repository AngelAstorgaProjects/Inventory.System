using System.ComponentModel;
using Inventory.System.Application.Common.Models.InventoryModels;
using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Domain.Entities;
using Inventory.System.Domain.Enums;
using Inventory.System.Infrastructure.Persistence.Helpers;
using Npgsql;

namespace Inventory.System.Infrastructure.Persistence.Repositories;

public class InventoryRepository : IInventoryRepository
{
    private readonly DbSession _dbSession;

    public InventoryRepository(DbSession dbSession)
    {
        _dbSession = dbSession;
    }

    public async Task<IReadOnlyList<LockedProductStock>> LockProductsStockAsync(IReadOnlyCollection<int> productIds)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT * FROM lock_products_stock(@product_ids)", connection, _dbSession.Transaction);
        command.Parameters.AddWithValue("product_ids", productIds.ToArray());
        await using var reader = await command.ExecuteReaderAsync();

        var products = new List<LockedProductStock>();
        while (await reader.ReadAsync())
        {
            products.Add(new LockedProductStock(
                reader.GetInt32(reader.GetOrdinal("id")),
                reader.GetString(reader.GetOrdinal("name")),
                reader.GetDecimal(reader.GetOrdinal("unit_price")),
                reader.GetInt32(reader.GetOrdinal("stock_quantity")),
                reader.GetBoolean(reader.GetOrdinal("is_active"))
            ));
        }

        return products;
    }

    public async Task<bool> UpdateProductStockAsync(StockMovement movement)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT update_product_stock(@product_id, @previous_stock, @new_stock)", connection, _dbSession.Transaction);
        command.Parameters.AddWithValue("product_id", movement.ProductId);
        command.Parameters.AddWithValue("previous_stock", movement.PreviousStock);
        command.Parameters.AddWithValue("new_stock", movement.NewStock);
        return (bool)(await command.ExecuteScalarAsync())!;
    }

    public async Task<Guid> CreateStockMovementAsync(StockMovement movement)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT create_stock_movement(@product_id, @user_id, @sale_id, @movement_type, @previous_stock, @new_stock, @reason)",
            connection, _dbSession.Transaction);
        command.Parameters.AddWithValue("product_id", movement.ProductId);
        command.Parameters.AddWithValue("user_id", movement.UserId);
        command.Parameters.Add(new NpgsqlParameter<Guid?>("sale_id", movement.SaleId));
        command.Parameters.AddWithValue("movement_type", (short)movement.Type);
        command.Parameters.AddWithValue("previous_stock", movement.PreviousStock);
        command.Parameters.AddWithValue("new_stock", movement.NewStock);
        command.Parameters.AddWithValue("reason", (object?)movement.Reason ?? DBNull.Value);
        return (Guid)(await command.ExecuteScalarAsync())!;
    }

    public async Task<StockMovementDetail?> GetStockMovementByIdAsync(Guid id)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT * FROM get_stock_movement_by_id(@id)", connection);
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            return null;
        }

        var saleId = reader.GetOrdinal("sale_id");
        var reason = reader.GetOrdinal("reason");
        return new StockMovementDetail(
            reader.GetGuid(reader.GetOrdinal("id")),
            reader.GetInt32(reader.GetOrdinal("product_id")),
            reader.GetString(reader.GetOrdinal("product_name")),
            reader.IsDBNull(saleId) ? null : reader.GetGuid(saleId),
            (StockMovementType)reader.GetInt16(reader.GetOrdinal("movement_type")),
            reader.GetInt32(reader.GetOrdinal("quantity")),
            reader.GetInt32(reader.GetOrdinal("previous_stock")),
            reader.GetInt32(reader.GetOrdinal("new_stock")),
            reader.IsDBNull(reason) ? null : reader.GetString(reason),
            reader.GetString(reader.GetOrdinal("user_full_name")),
            reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("created_at"))
        );
    }

    public async Task<PaginationResult<StockMovementListItem>> GetPaginatedStockMovementsAsync(StockMovementPaginationFilters filters, CancellationToken ct)
    {
        var connection = await _dbSession.GetConnectionAsync(ct);
        await using var command = new NpgsqlCommand(
            "SELECT * FROM get_paginated_stock_movements(@page, @page_size, @search, @movement_type, @from, @to, @order_by, @order_direction, @product_id)",
            connection);
        command.Parameters.AddWithValue("page", filters.Page);
        command.Parameters.AddWithValue("page_size", filters.PageSize);
        command.Parameters.AddWithValue("search", (object?)SqlHelper.EscapeLike(filters.Search) ?? DBNull.Value);
        command.Parameters.AddWithValue("movement_type", (object?)(short?)filters.Type ?? DBNull.Value);
        command.Parameters.Add(new NpgsqlParameter<DateTimeOffset?>("from", filters.From));
        command.Parameters.Add(new NpgsqlParameter<DateTimeOffset?>("to", filters.To));
        command.Parameters.AddWithValue("order_by", (object?)filters.OrderBy?.ToString() ?? DBNull.Value);
        command.Parameters.AddWithValue("order_direction", (filters.OrderDirection ?? ListSortDirection.Ascending).ToString());
        command.Parameters.Add(new NpgsqlParameter<int?>("product_id", filters.ProductId));
        await using var reader = await command.ExecuteReaderAsync(ct);

        var items = new List<StockMovementListItem>();
        var total = 0;
        while (await reader.ReadAsync(ct))
        {
            total = (int)reader.GetInt64(reader.GetOrdinal("total_count"));
            var reason = reader.GetOrdinal("reason");
            var stockCountId = reader.GetOrdinal("stock_count_id");
            items.Add(new StockMovementListItem(
                reader.GetGuid(reader.GetOrdinal("id")),
                reader.GetInt32(reader.GetOrdinal("product_id")),
                reader.GetString(reader.GetOrdinal("product_name")),
                (StockMovementType)reader.GetInt16(reader.GetOrdinal("movement_type")),
                reader.GetInt32(reader.GetOrdinal("quantity")),
                reader.GetInt32(reader.GetOrdinal("previous_stock")),
                reader.GetInt32(reader.GetOrdinal("new_stock")),
                reader.IsDBNull(reason) ? null : reader.GetString(reason),
                reader.GetString(reader.GetOrdinal("user_full_name")),
                reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("created_at")),
                reader.IsDBNull(stockCountId) ? null : reader.GetGuid(stockCountId)
            ));
        }

        return new PaginationResult<StockMovementListItem>(items, filters.Page, filters.PageSize, total);
    }

    public async Task<IReadOnlyList<StockMovementReportRow>> GetStockMovementsReportAsync(StockMovementReportFilters filters, int limit, CancellationToken ct)
    {
        var connection = await _dbSession.GetConnectionAsync(ct);
        await using var command = new NpgsqlCommand(
            "SELECT * FROM get_stock_movements_report(@search, @movement_type, @from, @to, @limit)", connection);
        command.Parameters.AddWithValue("search", (object?)SqlHelper.EscapeLike(filters.Search) ?? DBNull.Value);
        command.Parameters.AddWithValue("movement_type", (object?)(short?)filters.Type ?? DBNull.Value);
        command.Parameters.AddWithValue("from", filters.From);
        command.Parameters.AddWithValue("to", filters.To);
        command.Parameters.AddWithValue("limit", limit);
        await using var reader = await command.ExecuteReaderAsync(ct);

        var rows = new List<StockMovementReportRow>();
        while (await reader.ReadAsync(ct))
        {
            var reason = reader.GetOrdinal("reason");
            var saleNumber = reader.GetOrdinal("sale_number");
            var unitPrice = reader.GetOrdinal("unit_price");
            rows.Add(new StockMovementReportRow(
                reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("created_at")),
                reader.GetString(reader.GetOrdinal("product_name")),
                reader.GetString(reader.GetOrdinal("barcode")),
                (StockMovementType)reader.GetInt16(reader.GetOrdinal("movement_type")),
                reader.GetInt32(reader.GetOrdinal("quantity")),
                reader.GetInt32(reader.GetOrdinal("previous_stock")),
                reader.GetInt32(reader.GetOrdinal("new_stock")),
                reader.IsDBNull(reason) ? null : reader.GetString(reason),
                reader.GetString(reader.GetOrdinal("user_full_name")),
                reader.IsDBNull(saleNumber) ? null : reader.GetString(saleNumber),
                reader.IsDBNull(unitPrice) ? null : reader.GetDecimal(unitPrice)
            ));
        }

        return rows;
    }
}

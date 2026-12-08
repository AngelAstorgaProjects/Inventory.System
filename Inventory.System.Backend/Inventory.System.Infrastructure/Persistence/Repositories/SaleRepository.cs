using System.ComponentModel;
using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Models.SaleModels;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Domain.Entities;
using Inventory.System.Domain.Enums;
using Inventory.System.Infrastructure.Persistence.Helpers;
using Npgsql;

namespace Inventory.System.Infrastructure.Persistence.Repositories;

public class SaleRepository : ISaleRepository
{
    private readonly DbSession _dbSession;

    public SaleRepository(DbSession dbSession)
    {
        _dbSession = dbSession;
    }

    public async Task<CreatedSale> CreateSaleAsync(Sale sale)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT * FROM create_sale(@id, @user_id, @cash_shift_id, @payment_method, @total_amount, @amount_received, @change_given, " +
            "@sold_at, @has_inactive_product, @sold_at_adjusted)",
            connection, _dbSession.Transaction);
        command.Parameters.AddWithValue("id", sale.Id);
        command.Parameters.AddWithValue("user_id", sale.UserId);
        command.Parameters.AddWithValue("cash_shift_id", sale.CashShiftId);
        command.Parameters.AddWithValue("payment_method", (short)sale.PaymentMethod);
        command.Parameters.AddWithValue("total_amount", sale.Total);
        command.Parameters.AddWithValue("amount_received", sale.AmountReceived);
        command.Parameters.AddWithValue("change_given", sale.Change);
        // Npgsql only writes TIMESTAMPTZ values in UTC
        command.Parameters.Add(new NpgsqlParameter<DateTimeOffset?>("sold_at", sale.Offline?.SoldAt.ToUniversalTime()));
        command.Parameters.AddWithValue("has_inactive_product", sale.Offline?.HasInactiveProduct ?? false);
        command.Parameters.AddWithValue("sold_at_adjusted", sale.Offline?.SoldAtAdjusted ?? false);
        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();

        return new CreatedSale(
            reader.GetGuid(reader.GetOrdinal("id")),
            reader.GetString(reader.GetOrdinal("sale_number"))
        );
    }

    public async Task<Guid> CreateSaleItemAsync(Guid saleId, SaleItem item)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT create_sale_item(@sale_id, @product_id, @quantity, @price, @catalog_price)", connection, _dbSession.Transaction);
        command.Parameters.AddWithValue("sale_id", saleId);
        command.Parameters.AddWithValue("product_id", item.ProductId);
        command.Parameters.AddWithValue("quantity", item.Quantity);
        command.Parameters.AddWithValue("price", item.Price);
        command.Parameters.Add(new NpgsqlParameter<decimal?>("catalog_price", item.CatalogPrice));
        return (Guid)(await command.ExecuteScalarAsync())!;
    }

    public async Task<SaleDetail?> GetSaleByIdAsync(Guid id)
    {
        var connection = await _dbSession.GetConnectionAsync();
        var items = new List<SaleDetailItem>();
        await using (var itemsCommand = new NpgsqlCommand("SELECT * FROM get_sale_items_by_sale_id(@id)", connection))
        {
            itemsCommand.Parameters.AddWithValue("id", id);
            await using var itemsReader = await itemsCommand.ExecuteReaderAsync();
            while (await itemsReader.ReadAsync())
            {
                var catalogPrice = itemsReader.GetOrdinal("catalog_price");
                var movementId = itemsReader.GetOrdinal("stock_movement_id");
                var previousStock = itemsReader.GetOrdinal("previous_stock");
                var newStock = itemsReader.GetOrdinal("new_stock");
                items.Add(new SaleDetailItem(
                    itemsReader.GetInt32(itemsReader.GetOrdinal("product_id")),
                    itemsReader.GetString(itemsReader.GetOrdinal("product_name")),
                    itemsReader.GetInt32(itemsReader.GetOrdinal("quantity")),
                    itemsReader.GetDecimal(itemsReader.GetOrdinal("price")),
                    itemsReader.IsDBNull(catalogPrice) ? null : itemsReader.GetDecimal(catalogPrice),
                    itemsReader.IsDBNull(movementId) ? null : itemsReader.GetGuid(movementId),
                    itemsReader.IsDBNull(previousStock) ? null : itemsReader.GetInt32(previousStock),
                    itemsReader.IsDBNull(newStock) ? null : itemsReader.GetInt32(newStock)
                ));
            }
        }

        await using var command = new NpgsqlCommand("SELECT * FROM get_sale_by_id(@id)", connection);
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new SaleDetail(
            reader.GetGuid(reader.GetOrdinal("id")),
            reader.GetString(reader.GetOrdinal("sale_number")),
            reader.GetInt32(reader.GetOrdinal("user_id")),
            reader.GetString(reader.GetOrdinal("user_full_name")),
            reader.GetGuid(reader.GetOrdinal("cash_shift_id")),
            (PaymentMethod)reader.GetInt16(reader.GetOrdinal("payment_method")),
            reader.GetDecimal(reader.GetOrdinal("total_amount")),
            reader.GetDecimal(reader.GetOrdinal("amount_received")),
            reader.GetDecimal(reader.GetOrdinal("change_given")),
            reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("created_at")),
            SyncedAtOf(reader),
            reader.GetBoolean(reader.GetOrdinal("is_late")),
            reader.GetBoolean(reader.GetOrdinal("has_price_change")),
            reader.GetBoolean(reader.GetOrdinal("has_inactive_product")),
            reader.GetBoolean(reader.GetOrdinal("sold_at_adjusted")),
            items
        );
    }

    public async Task<PaginationResult<SaleListItem>> GetPaginatedSalesAsync(SalePaginationFilters filters, CancellationToken ct)
    {
        var connection = await _dbSession.GetConnectionAsync(ct);
        await using var command = new NpgsqlCommand(
            "SELECT * FROM get_paginated_sales(@page, @page_size, @search, @user_id, @from, @to, @order_by, @order_direction)",
            connection);
        command.Parameters.AddWithValue("page", filters.Page);
        command.Parameters.AddWithValue("page_size", filters.PageSize);
        command.Parameters.AddWithValue("search", (object?)SqlHelper.EscapeLike(filters.Search) ?? DBNull.Value);
        command.Parameters.Add(new NpgsqlParameter<int?>("user_id", filters.UserId));
        command.Parameters.Add(new NpgsqlParameter<DateTimeOffset?>("from", filters.From));
        command.Parameters.Add(new NpgsqlParameter<DateTimeOffset?>("to", filters.To));
        command.Parameters.AddWithValue("order_by", (object?)filters.OrderBy?.ToString() ?? DBNull.Value);
        command.Parameters.AddWithValue("order_direction", (filters.OrderDirection ?? ListSortDirection.Ascending).ToString());
        await using var reader = await command.ExecuteReaderAsync(ct);

        var items = new List<SaleListItem>();
        var total = 0;
        while (await reader.ReadAsync(ct))
        {
            total = (int)reader.GetInt64(reader.GetOrdinal("total_count"));
            items.Add(new SaleListItem(
                reader.GetGuid(reader.GetOrdinal("id")),
                reader.GetString(reader.GetOrdinal("sale_number")),
                reader.GetInt32(reader.GetOrdinal("user_id")),
                reader.GetString(reader.GetOrdinal("user_full_name")),
                reader.GetInt64(reader.GetOrdinal("item_count")),
                reader.GetDecimal(reader.GetOrdinal("total_amount")),
                reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("created_at")),
                SyncedAtOf(reader),
                reader.GetBoolean(reader.GetOrdinal("is_late")),
                reader.GetBoolean(reader.GetOrdinal("has_price_change")),
                reader.GetBoolean(reader.GetOrdinal("has_inactive_product")),
                reader.GetBoolean(reader.GetOrdinal("sold_at_adjusted"))
            ));
        }

        return new PaginationResult<SaleListItem>(items, filters.Page, filters.PageSize, total);
    }

    private static DateTimeOffset? SyncedAtOf(NpgsqlDataReader reader)
    {
        var syncedAt = reader.GetOrdinal("synced_at");
        return reader.IsDBNull(syncedAt) ? null : reader.GetFieldValue<DateTimeOffset>(syncedAt);
    }
}

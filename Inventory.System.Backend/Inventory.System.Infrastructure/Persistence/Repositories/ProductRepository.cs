using System.ComponentModel;
using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Models.ProductModels;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Domain.Entities;
using Inventory.System.Infrastructure.Persistence.Helpers;
using Npgsql;

namespace Inventory.System.Infrastructure.Persistence.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly DbSession _dbSession;

    public ProductRepository(DbSession dbSession)
    {
        _dbSession = dbSession;
    }

    public async Task<ProductDetail?> GetProductByIdAsync(int id)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT * FROM get_product_by_id(@id)", connection);
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new ProductDetail(
            reader.GetInt32(reader.GetOrdinal("id")),
            reader.GetString(reader.GetOrdinal("name")),
            reader.GetDecimal(reader.GetOrdinal("unit_price")),
            reader.GetInt32(reader.GetOrdinal("stock_quantity")),
            reader.GetString(reader.GetOrdinal("barcode")),
            reader.GetBoolean(reader.GetOrdinal("is_active")),
            reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("created_at")),
            reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("updated_at"))
        );
    }

    public async Task<int?> CreateProductAsync(Product product)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT create_product(@name, @unit_price, @barcode)", connection);
        command.Parameters.AddWithValue("name", product.Name);
        command.Parameters.AddWithValue("unit_price", product.UnitPrice);
        command.Parameters.AddWithValue("barcode", product.Barcode);

        try
        {
            return (int)(await command.ExecuteScalarAsync())!;
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return null;
        }
    }

    public async Task<UpdateProductResult> UpdateProductAsync(Product product)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT update_product(@id, @name, @unit_price, @barcode)", connection);
        command.Parameters.AddWithValue("id", product.Id);
        command.Parameters.AddWithValue("name", product.Name);
        command.Parameters.AddWithValue("unit_price", product.UnitPrice);
        command.Parameters.AddWithValue("barcode", product.Barcode);

        try
        {
            var updated = (bool)(await command.ExecuteScalarAsync())!;
            return updated ? UpdateProductResult.Updated : UpdateProductResult.NotFound;
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return UpdateProductResult.BarcodeConflict;
        }
    }

    public async Task<bool> SetProductIsActiveAsync(int id, bool isActive)
    {
        var connection = await _dbSession.GetConnectionAsync();
        await using var command = new NpgsqlCommand("SELECT set_product_is_active(@id, @is_active)", connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("is_active", isActive);
        return (bool)(await command.ExecuteScalarAsync())!;
    }

    public async Task<PaginationResult<ProductListItem>> GetPaginatedProductsAsync(ProductPaginationFilters filters, CancellationToken ct)
    {
        var connection = await _dbSession.GetConnectionAsync(ct);
        await using var command = new NpgsqlCommand(
            "SELECT * FROM get_paginated_products(@page, @page_size, @search, @is_active, @order_by, @order_direction)", connection);
        command.Parameters.AddWithValue("page", filters.Page);
        command.Parameters.AddWithValue("page_size", filters.PageSize);
        command.Parameters.AddWithValue("search", (object?)SqlHelper.EscapeLike(filters.Search) ?? DBNull.Value);
        command.Parameters.AddWithValue("is_active", (object?)filters.IsActive ?? DBNull.Value);
        command.Parameters.AddWithValue("order_by", (object?)filters.OrderBy?.ToString() ?? DBNull.Value);
        command.Parameters.AddWithValue("order_direction", (filters.OrderDirection ?? ListSortDirection.Ascending).ToString());
        await using var reader = await command.ExecuteReaderAsync(ct);

        var items = new List<ProductListItem>();
        var total = 0;
        while (await reader.ReadAsync(ct))
        {
            total = (int)reader.GetInt64(reader.GetOrdinal("total_count"));
            items.Add(new ProductListItem(
                reader.GetInt32(reader.GetOrdinal("id")),
                reader.GetString(reader.GetOrdinal("name")),
                reader.GetDecimal(reader.GetOrdinal("unit_price")),
                reader.GetInt32(reader.GetOrdinal("stock_quantity")),
                reader.GetString(reader.GetOrdinal("barcode")),
                reader.GetBoolean(reader.GetOrdinal("is_active"))
            ));
        }

        return new PaginationResult<ProductListItem>(items, filters.Page, filters.PageSize, total);
    }
}

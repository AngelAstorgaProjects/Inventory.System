using Inventory.System.Application.Common.Models.DashboardModels;
using Inventory.System.Application.Interfaces.Persistence;
using Npgsql;

namespace Inventory.System.Infrastructure.Persistence.Repositories;

public class DashboardRepository : IDashboardRepository
{
    private readonly DbSession _dbSession;

    public DashboardRepository(DbSession dbSession)
    {
        _dbSession = dbSession;
    }

    public async Task<IReadOnlyList<DailySales>> GetDailySalesAsync(string timeZone, int days, CancellationToken ct)
    {
        var connection = await _dbSession.GetConnectionAsync(ct);
        await using var command = new NpgsqlCommand("SELECT * FROM get_daily_sales(@time_zone, @days)", connection);
        command.Parameters.AddWithValue("time_zone", timeZone);
        command.Parameters.AddWithValue("days", days);
        await using var reader = await command.ExecuteReaderAsync(ct);

        var dailySales = new List<DailySales>();
        while (await reader.ReadAsync(ct))
        {
            dailySales.Add(new DailySales(
                reader.GetFieldValue<DateOnly>(reader.GetOrdinal("sale_day")),
                reader.GetInt64(reader.GetOrdinal("sales_count")),
                reader.GetDecimal(reader.GetOrdinal("amount"))
            ));
        }

        return dailySales;
    }

    public async Task<ProductStockSummary> GetProductStockSummaryAsync(int lowStockMax, CancellationToken ct)
    {
        var connection = await _dbSession.GetConnectionAsync(ct);
        await using var command = new NpgsqlCommand("SELECT * FROM get_product_stock_summary(@low_stock_max)", connection);
        command.Parameters.AddWithValue("low_stock_max", lowStockMax);
        await using var reader = await command.ExecuteReaderAsync(ct);

        // Only aggregates: there is always one row
        await reader.ReadAsync(ct);
        return new ProductStockSummary(
            reader.GetInt64(reader.GetOrdinal("total_count")),
            reader.GetInt64(reader.GetOrdinal("active_count")),
            reader.GetInt64(reader.GetOrdinal("low_stock_count"))
        );
    }

    public async Task<IReadOnlyList<LowStockProduct>> GetLowStockProductsAsync(int lowStockMax, int limit, CancellationToken ct)
    {
        var connection = await _dbSession.GetConnectionAsync(ct);
        await using var command = new NpgsqlCommand("SELECT * FROM get_low_stock_products(@low_stock_max, @limit)", connection);
        command.Parameters.AddWithValue("low_stock_max", lowStockMax);
        command.Parameters.AddWithValue("limit", limit);
        await using var reader = await command.ExecuteReaderAsync(ct);

        var products = new List<LowStockProduct>();
        while (await reader.ReadAsync(ct))
        {
            products.Add(new LowStockProduct(
                reader.GetInt32(reader.GetOrdinal("id")),
                reader.GetString(reader.GetOrdinal("name")),
                reader.GetInt32(reader.GetOrdinal("stock_quantity"))
            ));
        }

        return products;
    }
}

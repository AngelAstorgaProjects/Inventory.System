using Inventory.System.Application.Common.Models.DashboardModels;

namespace Inventory.System.Application.Interfaces.Persistence;

public interface IDashboardRepository
{
    // timeZone is an IANA id
    Task<IReadOnlyList<DailySales>> GetDailySalesAsync(string timeZone, int days, CancellationToken ct);

    Task<ProductStockSummary> GetProductStockSummaryAsync(int lowStockMax, CancellationToken ct);

    Task<IReadOnlyList<LowStockProduct>> GetLowStockProductsAsync(int lowStockMax, int limit, CancellationToken ct);
}

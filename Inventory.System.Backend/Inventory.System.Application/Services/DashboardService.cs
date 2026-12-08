using Inventory.System.Application.Common.Models.DashboardModels;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Application.Interfaces.Services;

namespace Inventory.System.Application.Services;

public class DashboardService : IDashboardService
{
    private const int Days = 7;
    private const int LowStockMax = 5;
    private const int LowStockListSize = 8;

    private readonly IDashboardRepository _dashboardRepository;

    public DashboardService(IDashboardRepository dashboardRepository)
    {
        _dashboardRepository = dashboardRepository;
    }

    public async Task<DashboardSummary> GetSummaryAsync(string timeZone, CancellationToken ct) => new(
        await _dashboardRepository.GetDailySalesAsync(timeZone, Days, ct),
        await _dashboardRepository.GetProductStockSummaryAsync(LowStockMax, ct),
        LowStockMax,
        await _dashboardRepository.GetLowStockProductsAsync(LowStockMax, LowStockListSize, ct));
}

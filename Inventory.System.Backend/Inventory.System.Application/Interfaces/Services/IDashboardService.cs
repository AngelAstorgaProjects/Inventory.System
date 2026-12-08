using Inventory.System.Application.Common.Models.DashboardModels;

namespace Inventory.System.Application.Interfaces.Services;

public interface IDashboardService
{
    // timeZone is an IANA id
    Task<DashboardSummary> GetSummaryAsync(string timeZone, CancellationToken ct);
}

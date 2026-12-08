using Inventory.System.Application.Common.Models.ReportModels;

namespace Inventory.System.Application.Interfaces.Services;

public interface IReportRunService
{
    // Sends every report that is due. One that fails is saved as failed and stays due for the next run.
    Task<ReportRunSummary> RunDueReportsAsync();
}

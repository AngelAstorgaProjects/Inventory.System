using Inventory.System.Application.Common.Models.ReportModels;
using Inventory.System.Application.Common.Results;

namespace Inventory.System.Application.Interfaces.Services;

public interface IReportScheduleService
{
    Task<IReadOnlyList<ReportSchedule>> GetReportSchedulesAsync();

    Task<Result<Guid>> CreateReportScheduleAsync(SaveReportScheduleCommand command, int currentUserId);

    // Starts again from now: a period still pending is not sent
    Task<Result> UpdateReportScheduleAsync(Guid id, SaveReportScheduleCommand command);

    // Activating starts from now: what happened while it was inactive is not sent
    Task<Result> SetReportScheduleIsActiveAsync(Guid id, bool isActive);
}

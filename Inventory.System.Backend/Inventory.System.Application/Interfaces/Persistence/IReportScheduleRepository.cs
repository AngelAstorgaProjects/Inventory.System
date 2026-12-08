using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Models.ReportModels;

namespace Inventory.System.Application.Interfaces.Persistence;

public interface IReportScheduleRepository
{
    Task<IReadOnlyList<ReportSchedule>> GetReportSchedulesAsync();

    Task<ReportSchedule?> GetReportScheduleByIdAsync(Guid id);

    // Null when the frequency already has a schedule
    Task<Guid?> CreateReportScheduleAsync(int userId, SaveReportScheduleCommand command, DateTimeOffset nextRunAt);

    // Clears the last failure
    Task<SaveReportScheduleResult> UpdateReportScheduleAsync(Guid id, SaveReportScheduleCommand command, DateTimeOffset nextRunAt);

    // Clears the last failure. False when the schedule does not exist.
    Task<bool> SetReportScheduleIsActiveAsync(Guid id, bool isActive, DateTimeOffset nextRunAt);

    // Active schedules whose next run has arrived
    Task<IReadOnlyList<Guid>> GetDueReportScheduleIdsAsync(DateTimeOffset now);

    // Call inside IUnitOfWork.ExecuteInTransactionAsync: the lock lasts until it ends.
    // Null when another run holds it or it is no longer due.
    Task<ReportSchedule?> LockDueReportScheduleAsync(Guid id, DateTimeOffset now);

    // Clears the last failure
    Task CompleteReportScheduleRunAsync(Guid id, DateTimeOffset nextRunAt);

    // Keeps the next run, so the report stays due. Does nothing if the schedule is no longer due.
    Task FailReportScheduleRunAsync(Guid id, DateTimeOffset failedAt, string error);

    Task<IReadOnlyList<string>> GetActiveAdministratorEmailsAsync();
}

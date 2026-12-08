using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Models.ReportModels;
using Inventory.System.Application.Interfaces.Persistence;

namespace Inventory.System.Tests.Unit.Fakes;

// Stands in for the database: answers what the SQL functions of a run would answer
public sealed class FakeReportScheduleRepository : IReportScheduleRepository
{
    public List<ReportSchedule> Schedules { get; } = [];
    public List<string> AdministratorEmails { get; } = ["ana@example.com", "luis@example.com"];
    // Schedules that another run holds
    public HashSet<Guid> Taken { get; } = [];

    public List<(Guid Id, DateTimeOffset NextRunAt)> Completed { get; } = [];
    public List<(Guid Id, DateTimeOffset FailedAt, string Error)> Failed { get; } = [];

    private IEnumerable<ReportSchedule> Due(DateTimeOffset now) => Schedules.Where(s => s.IsActive && s.NextRunAt <= now);

    public Task<IReadOnlyList<Guid>> GetDueReportScheduleIdsAsync(DateTimeOffset now) =>
        Task.FromResult<IReadOnlyList<Guid>>(Due(now).Select(s => s.Id).ToList());

    public Task<ReportSchedule?> LockDueReportScheduleAsync(Guid id, DateTimeOffset now) =>
        Task.FromResult(Due(now).SingleOrDefault(s => s.Id == id && !Taken.Contains(id)));

    public Task CompleteReportScheduleRunAsync(Guid id, DateTimeOffset nextRunAt)
    {
        Completed.Add((id, nextRunAt));
        return Task.CompletedTask;
    }

    public Task FailReportScheduleRunAsync(Guid id, DateTimeOffset failedAt, string error)
    {
        Failed.Add((id, failedAt, error));
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<string>> GetActiveAdministratorEmailsAsync() =>
        Task.FromResult<IReadOnlyList<string>>(AdministratorEmails);

    // The integration tests cover the management of the schedules
    public Task<IReadOnlyList<ReportSchedule>> GetReportSchedulesAsync() => throw new NotSupportedException();

    public Task<ReportSchedule?> GetReportScheduleByIdAsync(Guid id) => throw new NotSupportedException();

    public Task<Guid?> CreateReportScheduleAsync(int userId, SaveReportScheduleCommand command, DateTimeOffset nextRunAt) =>
        throw new NotSupportedException();

    public Task<SaveReportScheduleResult> UpdateReportScheduleAsync(Guid id, SaveReportScheduleCommand command, DateTimeOffset nextRunAt) =>
        throw new NotSupportedException();

    public Task<bool> SetReportScheduleIsActiveAsync(Guid id, bool isActive, DateTimeOffset nextRunAt) => throw new NotSupportedException();
}

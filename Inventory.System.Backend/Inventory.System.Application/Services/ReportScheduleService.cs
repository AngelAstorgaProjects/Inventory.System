using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Errors;
using Inventory.System.Application.Common.Models.ReportModels;
using Inventory.System.Application.Common.Results;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Application.Interfaces.Services;
using Inventory.System.Domain.Entities;
using Inventory.System.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Inventory.System.Application.Services;

public class ReportScheduleService : IReportScheduleService
{
    private readonly IReportScheduleRepository _scheduleRepository;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ReportScheduleService> _logger;

    public ReportScheduleService(
        IReportScheduleRepository scheduleRepository,
        TimeProvider timeProvider,
        ILogger<ReportScheduleService> logger)
    {
        _scheduleRepository = scheduleRepository;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public Task<IReadOnlyList<ReportSchedule>> GetReportSchedulesAsync() => _scheduleRepository.GetReportSchedulesAsync();

    public async Task<Result<Guid>> CreateReportScheduleAsync(SaveReportScheduleCommand command, int currentUserId)
    {
        var id = await _scheduleRepository.CreateReportScheduleAsync(currentUserId, command, NextRun(command.Frequency, command.TimeZone));
        if (id is null)
        {
            _logger.LogWarning("Report schedule not created: there is already a {Frequency} one", command.Frequency);
            return Result<Guid>.Failure(ReportScheduleErrors.FrequencyAlreadyExists);
        }

        _logger.LogInformation("Report schedule {ReportScheduleId} created by user {UserId}", id, currentUserId);
        return Result<Guid>.Success(id.Value);
    }

    public async Task<Result> UpdateReportScheduleAsync(Guid id, SaveReportScheduleCommand command)
    {
        var result = await _scheduleRepository.UpdateReportScheduleAsync(id, command, NextRun(command.Frequency, command.TimeZone));
        switch (result)
        {
            case SaveReportScheduleResult.Saved:
                _logger.LogInformation("Report schedule {ReportScheduleId} updated", id);
                return Result.Success();
            case SaveReportScheduleResult.NotFound:
                _logger.LogWarning("Report schedule {ReportScheduleId} not found for update", id);
                return Result.Failure(ReportScheduleErrors.NotFound);
            default:
                _logger.LogWarning("Report schedule {ReportScheduleId} not updated: there is already a {Frequency} one", id, command.Frequency);
                return Result.Failure(ReportScheduleErrors.FrequencyAlreadyExists);
        }
    }

    public async Task<Result> SetReportScheduleIsActiveAsync(Guid id, bool isActive)
    {
        var schedule = await _scheduleRepository.GetReportScheduleByIdAsync(id);

        // Activating an active schedule must not move its next run: it would lose the period still pending
        if (schedule?.IsActive == isActive)
        {
            return Result.Success();
        }

        if (schedule is null
            || !await _scheduleRepository.SetReportScheduleIsActiveAsync(id, isActive, NextRun(schedule.Frequency, schedule.TimeZone)))
        {
            _logger.LogWarning("Report schedule {ReportScheduleId} not found for status change", id);
            return Result.Failure(ReportScheduleErrors.NotFound);
        }

        _logger.LogInformation("Report schedule {ReportScheduleId} status set to {IsActive}", id, isActive);
        return Result.Success();
    }

    private DateTimeOffset NextRun(ReportFrequency frequency, string timeZone) =>
        ReportCalendar.NextRun(frequency, TimeZoneInfo.FindSystemTimeZoneById(timeZone), _timeProvider.GetUtcNow());
}

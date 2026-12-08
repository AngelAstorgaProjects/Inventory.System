using Inventory.System.Application.Common.Models.InventoryModels;
using Inventory.System.Application.Common.Models.ReportModels;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Application.Interfaces.Reports;
using Inventory.System.Application.Interfaces.Services;
using Inventory.System.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Inventory.System.Application.Services;

public class ReportRunService : IReportRunService
{
    private const int MaxAttempts = 2;

    private readonly IReportScheduleRepository _scheduleRepository;
    private readonly IInventoryService _inventoryService;
    private readonly IReportEmailSender _emailSender;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ReportRunService> _logger;

    public ReportRunService(
        IReportScheduleRepository scheduleRepository,
        IInventoryService inventoryService,
        IReportEmailSender emailSender,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        ILogger<ReportRunService> logger)
    {
        _scheduleRepository = scheduleRepository;
        _inventoryService = inventoryService;
        _emailSender = emailSender;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<ReportRunSummary> RunDueReportsAsync()
    {
        var now = _timeProvider.GetUtcNow();
        var sent = 0;
        var failed = 0;

        foreach (var id in await _scheduleRepository.GetDueReportScheduleIdsAsync(now))
        {
            for (var attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                try
                {
                    if (await SendReportAsync(id, now))
                    {
                        sent++;
                    }

                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Report schedule {ReportScheduleId} failed on attempt {Attempt}", id, attempt);
                    if (attempt == MaxAttempts)
                    {
                        failed++;
                        await _scheduleRepository.FailReportScheduleRunAsync(id, now,
                            ex is ReportException ? ex.Message : "No se pudo generar el reporte.");
                    }
                }
            }
        }

        _logger.LogInformation("Scheduled reports run: {Sent} sent, {Failed} failed", sent, failed);
        return new ReportRunSummary(sent, failed);
    }

    // False when there was nothing to send: another run has the schedule or it is no longer due.
    // The row stays locked until the email is sent, so two runs cannot send the same report.
    private async Task<bool> SendReportAsync(Guid id, DateTimeOffset now)
    {
        var sent = false;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var schedule = await _scheduleRepository.LockDueReportScheduleAsync(id, now);
            if (schedule is null)
            {
                return;
            }

            var recipients = await _scheduleRepository.GetActiveAdministratorEmailsAsync();
            if (recipients.Count == 0)
            {
                throw new ReportException("No hay administradores activos para recibir el reporte.");
            }

            var zone = TimeZoneInfo.FindSystemTimeZoneById(schedule.TimeZone);
            var (from, to) = ReportCalendar.PendingPeriod(schedule.Frequency, zone, schedule.NextRunAt, now);
            var report = await _inventoryService.ExportStockMovementsAsync(
                new StockMovementReportFilters(null, null, from, to, zone), schedule.UserId, CancellationToken.None);
            if (!report.IsSuccess)
            {
                throw new ReportException(report.Error!.Message);
            }

            await _emailSender.SendAsync(ToEmail(recipients, report.Value!, LocalDay(from, zone), LocalDay(to.AddTicks(-1), zone)));
            await _scheduleRepository.CompleteReportScheduleRunAsync(id, ReportCalendar.NextRun(schedule.Frequency, zone, now));
            sent = true;
        });

        return sent;
    }

    private static DateOnly LocalDay(DateTimeOffset instant, TimeZoneInfo zone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, zone).DateTime);

    private static ReportEmail ToEmail(IReadOnlyList<string> recipients, StockMovementReport report, DateOnly first, DateOnly last)
    {
        string Period(string format, string separator) =>
            first == last ? first.ToString(format) : first.ToString(format) + separator + last.ToString(format);

        var body = report.RowCount switch
        {
            0 => "No hubo movimientos en este periodo.",
            1 => "Se adjunta el reporte con 1 movimiento.",
            _ => $"Se adjunta el reporte con {report.RowCount} movimientos."
        };

        return new ReportEmail(
            recipients,
            "Reporte de movimientos: " + Period("dd'/'MM'/'yyyy", " a "),
            body,
            $"movimientos-{Period("yyyy'-'MM'-'dd", "-a-")}.xlsx",
            report.Content);
    }
}

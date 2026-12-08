using Inventory.System.Application.Common.Errors;
using Inventory.System.Application.Common.Models.ReportModels;
using Inventory.System.Application.Common.Models.UserModels;
using Inventory.System.Application.Services;
using Inventory.System.Domain.Enums;
using Inventory.System.Infrastructure.Services;
using Inventory.System.Tests.Unit.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace Inventory.System.Tests.Unit.Reports;

public sealed class ReportRunServiceTests
{
    // Monday 2026-12-14, 03:00 in Mexico City
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-14T09:00Z");
    private static readonly DateTimeOffset Today = DateTimeOffset.Parse("2026-12-14T06:00Z");

    private readonly FakeReportScheduleRepository _schedules = new();
    private readonly FakeReportEmailSender _emails = new();
    private readonly FakeInventoryRepository _inventory = new() { ReportRows = 42 };
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly ReportRunService _service;

    public ReportRunServiceTests()
    {
        var users = new FakeUserRepository
        {
            StoredUser = new UserDetail(9, "ana", "Ana", "López", "ana@example.com", UserRole.Administrator, true, default, default)
        };
        var inventoryService = new InventoryService(
            _inventory, users, _unitOfWork, new ExcelStockMovementReportBuilder(), NullLogger<InventoryService>.Instance);
        _service = new ReportRunService(
            _schedules, inventoryService, _emails, _unitOfWork, new FixedTime(), NullLogger<ReportRunService>.Instance);
    }

    private Guid AddSchedule(ReportFrequency frequency, DateTimeOffset? nextRunAt = null)
    {
        var schedule = new ReportSchedule(Guid.NewGuid(), 9, frequency, "America/Mexico_City", true, nextRunAt ?? Today, null, null);
        _schedules.Schedules.Add(schedule);
        return schedule.Id;
    }

    [Fact]
    public async Task Run_WithNothingDue_SendsNothing()
    {
        AddSchedule(ReportFrequency.Daily, Now.AddSeconds(1));

        Assert.Equal(new ReportRunSummary(0, 0), await _service.RunDueReportsAsync());
        Assert.Empty(_emails.Sent);
    }

    [Fact]
    public async Task Run_SendsThePeriodToTheAdministrators_AndMovesTheNextRun()
    {
        var id = AddSchedule(ReportFrequency.Weekly);

        Assert.Equal(new ReportRunSummary(1, 0), await _service.RunDueReportsAsync());

        var email = Assert.Single(_emails.Sent);
        Assert.Equal(["ana@example.com", "luis@example.com"], email.Recipients);
        Assert.Equal("Reporte de movimientos: 07/12/2026 a 13/12/2026", email.Subject);
        Assert.Equal("Se adjunta el reporte con 42 movimientos.", email.Body);
        Assert.Equal("movimientos-2026-12-07-a-2026-12-13.xlsx", email.FileName);
        Assert.NotEmpty(email.Content);
        Assert.Equal([(id, Today.AddDays(7))], _schedules.Completed);
        Assert.Empty(_schedules.Failed);
    }

    [Theory]
    [InlineData(1, "Se adjunta el reporte con 1 movimiento.")]
    [InlineData(0, "No hubo movimientos en este periodo.")]
    public async Task Run_OfOneDay_NamesThatDay_AndSaysHowManyMovementsItHas(int rows, string body)
    {
        _inventory.ReportRows = rows;
        AddSchedule(ReportFrequency.Daily);

        await _service.RunDueReportsAsync();

        var email = Assert.Single(_emails.Sent);
        Assert.Equal(("Reporte de movimientos: 13/12/2026", "movimientos-2026-12-13.xlsx", body), (email.Subject, email.FileName, email.Body));
    }

    [Fact]
    public async Task Run_WhenTheFirstAttemptFails_SendsOnTheSecond()
    {
        AddSchedule(ReportFrequency.Daily);
        _emails.FailNext(1);

        Assert.Equal(new ReportRunSummary(1, 0), await _service.RunDueReportsAsync());

        Assert.Single(_emails.Sent);
        // A failed SQL command breaks its transaction, so each attempt needs its own
        Assert.Equal(2, _unitOfWork.Transactions);
        Assert.Empty(_schedules.Failed);
    }

    [Fact]
    public async Task Run_WhenBothAttemptsFail_SavesTheFailure_AndKeepsTheNextRun()
    {
        var id = AddSchedule(ReportFrequency.Daily);
        _emails.FailNext(2);

        Assert.Equal(new ReportRunSummary(0, 1), await _service.RunDueReportsAsync());

        Assert.Equal([(id, Now, FakeReportEmailSender.FailureMessage)], _schedules.Failed);
        Assert.Empty(_schedules.Completed);
    }

    [Fact]
    public async Task Run_WhenOneFails_StillSendsTheOthers()
    {
        var daily = AddSchedule(ReportFrequency.Daily);
        var weekly = AddSchedule(ReportFrequency.Weekly);
        _emails.FailNext(2);

        Assert.Equal(new ReportRunSummary(1, 1), await _service.RunDueReportsAsync());

        Assert.Equal(daily, Assert.Single(_schedules.Failed).Id);
        Assert.Equal(weekly, Assert.Single(_schedules.Completed).Id);
    }

    [Fact]
    public async Task Run_WhenTheScheduleIsTaken_SkipsIt()
    {
        _schedules.Taken.Add(AddSchedule(ReportFrequency.Daily));

        Assert.Equal(new ReportRunSummary(0, 0), await _service.RunDueReportsAsync());
        Assert.Empty(_emails.Sent);
        Assert.Empty(_schedules.Failed);
    }

    [Fact]
    public async Task Run_WithoutActiveAdministrators_SavesTheFailure()
    {
        _schedules.AdministratorEmails.Clear();
        AddSchedule(ReportFrequency.Daily);

        await _service.RunDueReportsAsync();

        Assert.Empty(_emails.Sent);
        Assert.Equal("No hay administradores activos para recibir el reporte.", Assert.Single(_schedules.Failed).Error);
    }

    [Fact]
    public async Task Run_WhenTheReportIsTooLarge_SavesThatError()
    {
        _inventory.ReportRows = InventoryService.ReportMaxRows + 1;
        AddSchedule(ReportFrequency.Daily);

        await _service.RunDueReportsAsync();

        Assert.Equal(InventoryErrors.ReportTooLarge.Message, Assert.Single(_schedules.Failed).Error);
    }

    [Fact]
    public async Task Run_WithAnUnexpectedError_SavesAGenericMessage()
    {
        AddSchedule(ReportFrequency.Daily);
        _emails.BeforeSend = () => throw new InvalidOperationException("secret detail");

        await _service.RunDueReportsAsync();

        Assert.Equal("No se pudo generar el reporte.", Assert.Single(_schedules.Failed).Error);
    }

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}

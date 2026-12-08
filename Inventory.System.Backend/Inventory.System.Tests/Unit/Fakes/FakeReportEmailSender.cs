using System.Collections.Concurrent;
using Inventory.System.Application.Common.Models.ReportModels;
using Inventory.System.Application.Interfaces.Reports;

namespace Inventory.System.Tests.Unit.Fakes;

// Keeps the emails instead of sending them
public sealed class FakeReportEmailSender : IReportEmailSender
{
    public const string FailureMessage = "No se pudo enviar el correo.";

    private int _failures;

    public ConcurrentQueue<ReportEmail> Sent { get; } = [];
    // Runs before each email is kept, e.g. to hold it
    public Func<Task>? BeforeSend { get; set; }

    public void FailNext(int times) => _failures = times;

    public async Task SendAsync(ReportEmail email)
    {
        if (BeforeSend is not null)
        {
            await BeforeSend();
        }

        if (_failures > 0)
        {
            _failures--;
            throw new ReportException(FailureMessage);
        }

        Sent.Enqueue(email);
    }
}

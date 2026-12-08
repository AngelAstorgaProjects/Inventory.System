using Inventory.System.Application.Common.Models.ReportModels;

namespace Inventory.System.Application.Interfaces.Reports;

public interface IReportEmailSender
{
    // Throws ReportException when the email is not accepted
    Task SendAsync(ReportEmail email);
}

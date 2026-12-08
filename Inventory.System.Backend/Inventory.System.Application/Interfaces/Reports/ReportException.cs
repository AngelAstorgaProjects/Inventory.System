namespace Inventory.System.Application.Interfaces.Reports;

// Why a scheduled report was not sent. The administrator reads the message: no keys, addresses or technical details.
public class ReportException(string message) : Exception(message);

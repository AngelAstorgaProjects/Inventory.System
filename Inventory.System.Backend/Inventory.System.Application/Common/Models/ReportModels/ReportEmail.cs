namespace Inventory.System.Application.Common.Models.ReportModels;

public record ReportEmail(IReadOnlyList<string> Recipients, string Subject, string Body, string FileName, byte[] Content);

using Inventory.System.Domain.Enums;

namespace Inventory.System.Application.Common.Models.ReportModels;

// LastFailedAt and LastError are null when the last run succeeded or there has been none
public record ReportSchedule(
    Guid Id,
    int UserId,
    ReportFrequency Frequency,
    string TimeZone,
    bool IsActive,
    DateTimeOffset NextRunAt,
    DateTimeOffset? LastFailedAt,
    string? LastError);

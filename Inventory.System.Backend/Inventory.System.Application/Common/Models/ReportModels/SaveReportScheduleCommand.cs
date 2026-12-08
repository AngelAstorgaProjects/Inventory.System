using Inventory.System.Domain.Enums;

namespace Inventory.System.Application.Common.Models.ReportModels;

// TimeZone is an IANA id: it decides when each period starts
public record SaveReportScheduleCommand(ReportFrequency Frequency, string TimeZone);

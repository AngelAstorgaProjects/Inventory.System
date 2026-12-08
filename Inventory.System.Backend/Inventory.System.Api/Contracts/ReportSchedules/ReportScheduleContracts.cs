using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Inventory.System.Application.Common.Models.ReportModels;
using Inventory.System.Domain.Enums;

namespace Inventory.System.Api.Contracts.ReportSchedules;

// TimeZone is the IANA id of the browser: it decides when each period starts.
public record SaveReportScheduleRequest(
    [property: JsonRequired][EnumDataType(typeof(ReportFrequency))] ReportFrequency Frequency,
    [Required, MaxLength(100)] string TimeZone) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(TimeZone, out var zone) || !zone.HasIanaId)
        {
            yield return new ValidationResult("La zona horaria no existe.", [nameof(TimeZone)]);
        }
    }

    public SaveReportScheduleCommand ToCommand() => new(Frequency, TimeZone);
}

public record SetReportScheduleStatusRequest([property: JsonRequired] bool IsActive);

public record CreatedReportScheduleResponse(Guid Id);

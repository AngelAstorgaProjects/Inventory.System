using System.ComponentModel.DataAnnotations;

namespace Inventory.System.Api.Contracts.Dashboard;

// TimeZone is the IANA id of the browser: it decides when each day starts.
public record GetDashboardQuery([Required, MaxLength(100)] string TimeZone) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // .NET also finds Windows ids, which PostgreSQL does not know
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(TimeZone, out var zone) || !zone.HasIanaId)
        {
            yield return new ValidationResult("La zona horaria no existe.", [nameof(TimeZone)]);
        }
    }
}

using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Models.InventoryModels;
using Inventory.System.Domain.Entities;
using Inventory.System.Domain.Enums;

namespace Inventory.System.Api.Contracts.Inventory;

// From is inclusive and To exclusive: the frontend sends the start of the first day and of the day after the last one
public record GetStockMovementsQuery(
    [Range(1, int.MaxValue)] int Page = 1,
    [Range(1, 100)] int PageSize = 10,
    [MaxLength(100)] string? Search = null,
    [EnumDataType(typeof(StockMovementType))] StockMovementType? Type = null,
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    StockMovementOrderBy? OrderBy = null,
    ListSortDirection? OrderDirection = null,
    int? ProductId = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From > To)
        {
            yield return new ValidationResult("La fecha inicial no puede ser posterior a la final.", [nameof(From), nameof(To)]);
        }
    }

    public StockMovementPaginationFilters ToFilters() => new()
    {
        Page = Page,
        PageSize = PageSize,
        Search = Search,
        Type = Type,
        From = From,
        To = To,
        OrderBy = OrderBy,
        OrderDirection = OrderDirection,
        ProductId = ProductId
    };
}

// The filters of the list without paging. The period is required, From inclusive and To exclusive.
// TimeZone is the IANA id of the browser: the API may run in UTC and the file shows local dates.
public record ExportStockMovementsQuery(
    [Required] DateTimeOffset? From,
    [Required] DateTimeOffset? To,
    [Required, MaxLength(100)] string TimeZone,
    [MaxLength(100)] string? Search = null,
    [EnumDataType(typeof(StockMovementType))] StockMovementType? Type = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From >= To)
        {
            yield return new ValidationResult("La fecha inicial debe ser anterior a la final.", [nameof(From), nameof(To)]);
        }

        if (!TimeZoneInfo.TryFindSystemTimeZoneById(TimeZone, out _))
        {
            yield return new ValidationResult("La zona horaria no existe.", [nameof(TimeZone)]);
        }
    }

    // Npgsql only takes UTC instants
    public StockMovementReportFilters ToFilters() => new(
        Search, Type, From!.Value.ToUniversalTime(), To!.Value.ToUniversalTime(), TimeZoneInfo.FindSystemTimeZoneById(TimeZone));
}

public record EntryLineRequest(
    [property: JsonRequired] int ProductId,
    [property: JsonRequired][Range(StockMovement.QuantityMin, StockMovement.QuantityMax)] int Quantity);

public record RegisterEntryRequest(
    [Required, MinLength(1), MaxLength(StockMovement.MaxLines)] IReadOnlyList<EntryLineRequest> Lines,
    [MaxLength(StockMovement.ReasonMaxLength)] string? Reason = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        StockLines.Validate(Lines.Select(line => line?.ProductId).ToList(), "Un producto no puede repetirse en la misma entrada.");

    public RegisterEntryCommand ToCommand() =>
        new(Lines.Select(line => new EntryLine(line.ProductId, line.Quantity)).ToList(), Reason);
}

public record AdjustmentLineRequest(
    [property: JsonRequired] int ProductId,
    [property: JsonRequired][Range(0, int.MaxValue)] int ActualStock);

public record AdjustStockRequest(
    [Required, MinLength(1), MaxLength(StockMovement.MaxLines)] IReadOnlyList<AdjustmentLineRequest> Lines,
    [Required, MaxLength(StockMovement.ReasonMaxLength)] string Reason) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        StockLines.Validate(Lines.Select(line => line?.ProductId).ToList(), "Un producto no puede repetirse en el mismo ajuste.");

    public AdjustStockCommand ToCommand() =>
        new(Lines.Select(line => new AdjustmentLine(line.ProductId, line.ActualStock)).ToList(), Reason);
}

internal static class StockLines
{
    // A null id is a null line in the JSON
    public static IEnumerable<ValidationResult> Validate(IReadOnlyCollection<int?> productIds, string repeatedMessage)
    {
        if (productIds.Contains(null))
        {
            yield return new ValidationResult("Cada línea necesita producto y cantidad.", ["Lines"]);
        }
        else if (productIds.Distinct().Count() != productIds.Count)
        {
            yield return new ValidationResult(repeatedMessage, ["Lines"]);
        }
    }
}

public record CreatedStockMovementsResponse(IReadOnlyList<Guid> Ids);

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
    ListSortDirection? OrderDirection = null) : IValidatableObject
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
        OrderDirection = OrderDirection
    };
}

public record EntryLineRequest(
    [property: JsonRequired] int ProductId,
    [property: JsonRequired][Range(StockMovement.QuantityMin, StockMovement.QuantityMax)] int Quantity);

public record RegisterEntryRequest(
    [Required, MinLength(1), MaxLength(StockMovement.EntryMaxLines)] IReadOnlyList<EntryLineRequest> Lines,
    [MaxLength(StockMovement.ReasonMaxLength)] string? Reason = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Lines.Any(line => line is null))
        {
            yield return new ValidationResult("Cada línea necesita producto y cantidad.", [nameof(Lines)]);
            yield break;
        }

        if (Lines.Select(line => line.ProductId).Distinct().Count() != Lines.Count)
        {
            yield return new ValidationResult("Un producto no puede repetirse en la misma entrada.", [nameof(Lines)]);
        }
    }

    public RegisterEntryCommand ToCommand() =>
        new(Lines.Select(line => new EntryLine(line.ProductId, line.Quantity)).ToList(), Reason);
}

public record AdjustStockRequest(
    [property: JsonRequired] int ProductId,
    [property: JsonRequired][Range(0, int.MaxValue)] int ActualStock,
    [Required, MaxLength(StockMovement.ReasonMaxLength)] string Reason)
{
    public AdjustStockCommand ToCommand() => new(ProductId, ActualStock, Reason);
}

public record CreatedStockMovementResponse(Guid Id);

public record CreatedStockMovementsResponse(IReadOnlyList<Guid> Ids);

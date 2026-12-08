using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Inventory.System.Api.Contracts.Inventory;
using Inventory.System.Application.Common.Models.StockCountModels;
using Inventory.System.Domain.Entities;

namespace Inventory.System.Api.Contracts.StockCounts;

// Search matches the products counted. From is inclusive and To exclusive, as in GetStockMovementsQuery
public record GetStockCountsQuery(
    [Range(1, int.MaxValue)] int Page = 1,
    [Range(1, 100)] int PageSize = 10,
    [MaxLength(100)] string? Search = null,
    bool? HasPending = null,
    DateTimeOffset? From = null,
    DateTimeOffset? To = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From > To)
        {
            yield return new ValidationResult("La fecha inicial no puede ser posterior a la final.", [nameof(From), nameof(To)]);
        }
    }

    public StockCountPaginationFilters ToFilters() => new()
    {
        Page = Page,
        PageSize = PageSize,
        Search = Search,
        HasPending = HasPending,
        From = From,
        To = To
    };
}

public record StockCountLineRequest(
    [property: JsonRequired] int ProductId,
    [property: JsonRequired][Range(0, int.MaxValue)] int CountedStock);

public record RegisterStockCountRequest(
    [Required, MinLength(1), MaxLength(StockCount.MaxItems)] IReadOnlyList<StockCountLineRequest> Lines) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        StockLines.Validate(Lines.Select(line => line?.ProductId).ToList(), "Un producto no puede repetirse en el mismo conteo.");

    public RegisterStockCountCommand ToCommand() =>
        new(Lines.Select(line => new StockCountLine(line.ProductId, line.CountedStock)).ToList());
}

// ActualStock is required but can be null: an explicit null resolves the difference without an adjustment
public record ResolutionLineRequest(
    [property: JsonRequired] int ProductId,
    [property: JsonRequired][Range(0, int.MaxValue)] int? ActualStock);

public record ResolveStockCountRequest(
    [Required, MinLength(1), MaxLength(StockMovement.MaxLines)] IReadOnlyList<ResolutionLineRequest> Lines,
    [Required, MaxLength(StockMovement.ReasonMaxLength)] string Reason) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        StockLines.Validate(Lines.Select(line => line?.ProductId).ToList(), "Un producto no puede repetirse en la misma resolución.");

    public ResolveStockCountCommand ToCommand(Guid stockCountId) =>
        new(stockCountId, Lines.Select(line => new ResolutionLine(line.ProductId, line.ActualStock)).ToList(), Reason);
}

public record CreatedStockCountResponse(Guid Id);

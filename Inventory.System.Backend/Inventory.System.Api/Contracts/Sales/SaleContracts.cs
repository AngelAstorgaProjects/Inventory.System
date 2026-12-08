using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Inventory.System.Api.Contracts.Cash;
using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Models.SaleModels;
using Inventory.System.Domain.Entities;

namespace Inventory.System.Api.Contracts.Sales;

// From is inclusive and To exclusive on the sale date, as in GetStockMovementsQuery
public record GetSalesQuery(
    [Range(1, int.MaxValue)] int Page = 1,
    [Range(1, 100)] int PageSize = 10,
    [MaxLength(50)] string? Search = null,
    int? UserId = null,
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    SaleOrderBy? OrderBy = null,
    ListSortDirection? OrderDirection = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From > To)
        {
            yield return new ValidationResult("La fecha inicial no puede ser posterior a la final.", [nameof(From), nameof(To)]);
        }
    }

    public SalePaginationFilters ToFilters() => new()
    {
        Page = Page,
        PageSize = PageSize,
        Search = Search,
        UserId = UserId,
        From = From,
        To = To,
        OrderBy = OrderBy,
        OrderDirection = OrderDirection
    };
}

public record SaleItemRequest(
    [property: JsonRequired] int ProductId,
    [property: JsonRequired][Range(StockMovement.QuantityMin, StockMovement.QuantityMax)] int Quantity);

// No price per item: the API charges the price of each product. ExpectedTotal is the total the screen showed.
// Id is made by the client: the same sale sent twice is registered once.
public record RegisterSaleRequest(
    [property: JsonRequired] Guid Id,
    [Required, MinLength(1), MaxLength(Sale.MaxItems)] IReadOnlyList<SaleItemRequest> Items,
    [property: JsonRequired] decimal ExpectedTotal,
    [property: JsonRequired] decimal AmountReceived) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Id == Guid.Empty)
        {
            yield return new ValidationResult("La venta necesita un id.", [nameof(Id)]);
        }

        if (Items.Any(item => item is null))
        {
            yield return new ValidationResult("Cada producto necesita id y cantidad.", [nameof(Items)]);
        }
        else if (Items.Select(item => item.ProductId).Distinct().Count() != Items.Count)
        {
            yield return new ValidationResult("Un producto no puede repetirse en la misma venta.", [nameof(Items)]);
        }

        foreach (var error in CashAmount.Validate(ExpectedTotal, nameof(ExpectedTotal), "El total")
            .Concat(CashAmount.Validate(AmountReceived, nameof(AmountReceived), "El importe recibido")))
        {
            yield return error;
        }
    }

    public RegisterSaleCommand ToCommand() =>
        new(Id, Items.Select(item => new SaleLine(item.ProductId, item.Quantity)).ToList(), ExpectedTotal, AmountReceived);
}

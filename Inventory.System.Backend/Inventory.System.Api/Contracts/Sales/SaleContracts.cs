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
        foreach (var error in SaleRules.Validate(Id, Items.Select(item => item?.ProductId))
            .Concat(CashAmount.Validate(ExpectedTotal, nameof(ExpectedTotal), "El total"))
            .Concat(CashAmount.Validate(AmountReceived, nameof(AmountReceived), "El importe recibido")))
        {
            yield return error;
        }
    }

    public RegisterSaleCommand ToCommand() =>
        new(Id, Items.Select(item => new SaleLine(item.ProductId, item.Quantity)).ToList(), ExpectedTotal, AmountReceived);
}

public record OfflineSaleItemRequest(
    [property: JsonRequired] int ProductId,
    [property: JsonRequired][Range(StockMovement.QuantityMin, StockMovement.QuantityMax)] int Quantity,
    [property: JsonRequired] decimal UnitPrice);

// A sale charged without a connection. Devices keep these requests until they can send them, maybe after an update:
// a change here must still accept the ones already saved.
public record RegisterOfflineSaleRequest(
    [property: JsonRequired] Guid Id,
    [property: JsonRequired] Guid CashShiftId,
    [property: JsonRequired] int SellerUserId,
    [property: JsonRequired] DateTimeOffset SoldAt,
    [Required, MinLength(1), MaxLength(Sale.MaxItems)] IReadOnlyList<OfflineSaleItemRequest> Items,
    [property: JsonRequired] decimal AmountReceived) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var lines = Items.Where(item => item is not null).ToList();
        var prices = lines.SelectMany(line => CashAmount.Validate(line.UnitPrice, nameof(Items), "El precio")).ToList();
        // An unlimited price could overflow the total
        if (prices.Count > 0)
        {
            return prices;
        }

        return SaleRules.Validate(Id, Items.Select(item => item?.ProductId))
            .Concat(CashAmount.Validate(lines.Sum(line => line.Quantity * line.UnitPrice), nameof(Items), "El total"))
            .Concat(CashAmount.Validate(AmountReceived, nameof(AmountReceived), "El importe recibido"));
    }

    public RegisterOfflineSaleCommand ToCommand() =>
        new(Id, CashShiftId, SellerUserId, SoldAt,
            Items.Select(item => new OfflineSaleLine(item.ProductId, item.Quantity, item.UnitPrice)).ToList(), AmountReceived);
}

// A barcode scanned on the phone for the sale open on the computer
public record PublishScanRequest([Required, MaxLength(Product.BarcodeMaxLength)] string Barcode);

// Rules shared by the online and offline requests. A null product id is an item sent as null
internal static class SaleRules
{
    public static IEnumerable<ValidationResult> Validate(Guid id, IEnumerable<int?> productIds)
    {
        if (id == Guid.Empty)
        {
            yield return new ValidationResult("La venta necesita un id.", ["Id"]);
        }

        var ids = productIds.ToList();
        if (ids.Contains(null))
        {
            yield return new ValidationResult("Cada producto necesita id y cantidad.", ["Items"]);
        }
        else if (ids.Distinct().Count() != ids.Count)
        {
            yield return new ValidationResult("Un producto no puede repetirse en la misma venta.", ["Items"]);
        }
    }
}

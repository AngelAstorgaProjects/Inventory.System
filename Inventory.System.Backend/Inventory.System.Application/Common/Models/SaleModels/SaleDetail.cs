using Inventory.System.Domain.Enums;

namespace Inventory.System.Application.Common.Models.SaleModels;

// The marks of a sale made offline are explained in SaleListItem
public record SaleDetail(
    Guid Id,
    string SaleNumber,
    int UserId,
    string UserFullName,
    Guid CashShiftId,
    PaymentMethod PaymentMethod,
    decimal Total,
    decimal AmountReceived,
    decimal Change,
    DateTimeOffset CreatedAt,
    DateTimeOffset? SyncedAt,
    bool IsLate,
    bool HasPriceChange,
    bool HasInactiveProduct,
    bool SoldAtAdjusted,
    IReadOnlyList<SaleDetailItem> Items);

// Each item with the sale movement it generated; the movement fields are null only if it is missing.
// CatalogPrice is the price of the product when a sale made offline arrived; null for a sale registered online
public record SaleDetailItem(
    int ProductId,
    string ProductName,
    int Quantity,
    decimal Price,
    decimal? CatalogPrice,
    Guid? StockMovementId,
    int? PreviousStock,
    int? NewStock)
{
    public decimal Subtotal => Quantity * Price;
}

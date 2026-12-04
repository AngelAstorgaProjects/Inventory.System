using Inventory.System.Domain.Enums;

namespace Inventory.System.Application.Common.Models.SaleModels;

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
    IReadOnlyList<SaleDetailItem> Items);

// Each item with the sale movement it generated; the movement fields are null only if it is missing
public record SaleDetailItem(
    int ProductId,
    string ProductName,
    int Quantity,
    decimal Price,
    Guid? StockMovementId,
    int? PreviousStock,
    int? NewStock)
{
    public decimal Subtotal => Quantity * Price;
}

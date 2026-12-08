namespace Inventory.System.Application.Common.Models.SaleModels;

// UnitPrice is the one charged: without a connection the device could not know another
public record OfflineSaleLine(int ProductId, int Quantity, decimal UnitPrice);

// A sale already charged, sent when the connection came back
public record RegisterOfflineSaleCommand(
    Guid Id,
    Guid CashShiftId,
    int SellerUserId,
    DateTimeOffset SoldAt,
    IReadOnlyList<OfflineSaleLine> Lines,
    decimal AmountReceived);

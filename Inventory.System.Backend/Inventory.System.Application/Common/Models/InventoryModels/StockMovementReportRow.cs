using Inventory.System.Domain.Enums;

namespace Inventory.System.Application.Common.Models.InventoryModels;

// SaleNumber and UnitPrice (the price applied in the sale) are null when the movement is not a sale
public record StockMovementReportRow(
    DateTimeOffset CreatedAt,
    string ProductName,
    string Barcode,
    StockMovementType Type,
    int Quantity,
    int PreviousStock,
    int NewStock,
    string? Reason,
    string UserFullName,
    string? SaleNumber,
    decimal? UnitPrice)
{
    // Quantity is negative in a sale
    public decimal? Amount => -Quantity * UnitPrice;
}

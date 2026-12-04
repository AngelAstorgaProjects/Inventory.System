using Inventory.System.Domain.Enums;

namespace Inventory.System.Application.Common.Models.InventoryModels;

public record StockMovementDetail(
    Guid Id,
    int ProductId,
    string ProductName,
    Guid? SaleId,
    StockMovementType Type,
    int Quantity,
    int PreviousStock,
    int NewStock,
    string? Reason,
    string UserFullName,
    DateTimeOffset CreatedAt);

using Inventory.System.Domain.Enums;

namespace Inventory.System.Application.Common.Models.InventoryModels;

// Quantity is new minus previous stock: negative when the stock went down.
// StockCountId is the count whose difference this adjustment resolved, null for any other movement.
public record StockMovementListItem(
    Guid Id,
    int ProductId,
    string ProductName,
    StockMovementType Type,
    int Quantity,
    int PreviousStock,
    int NewStock,
    string? Reason,
    string UserFullName,
    DateTimeOffset CreatedAt,
    Guid? StockCountId);

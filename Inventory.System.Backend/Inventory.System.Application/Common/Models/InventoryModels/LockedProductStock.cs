namespace Inventory.System.Application.Common.Models.InventoryModels;

// Name and UnitPrice are read with the row locked: a sale charges this price
public record LockedProductStock(int Id, string Name, decimal UnitPrice, int StockQuantity, bool IsActive);

namespace Inventory.System.Application.Common.Models.InventoryModels;

public record LockedProductStock(int Id, int StockQuantity, bool IsActive);

namespace Inventory.System.Application.Common.Models.InventoryModels;

public record AdjustStockCommand(int ProductId, int ActualStock, string Reason);

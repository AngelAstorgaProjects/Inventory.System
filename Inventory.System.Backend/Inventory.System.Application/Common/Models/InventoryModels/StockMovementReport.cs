namespace Inventory.System.Application.Common.Models.InventoryModels;

// Content is an .xlsx file with one row per movement
public record StockMovementReport(byte[] Content, int RowCount);

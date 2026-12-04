namespace Inventory.System.Application.Common.Models.ProductModels;

public record ProductListItem(int Id, string Name, decimal UnitPrice, int StockQuantity, string Barcode, bool IsActive);

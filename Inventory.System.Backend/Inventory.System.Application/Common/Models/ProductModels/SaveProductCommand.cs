namespace Inventory.System.Application.Common.Models.ProductModels;
public record SaveProductCommand(string Name, decimal UnitPrice, string Barcode);
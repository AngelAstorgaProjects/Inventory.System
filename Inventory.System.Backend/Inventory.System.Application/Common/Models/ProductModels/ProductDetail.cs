namespace Inventory.System.Application.Common.Models.ProductModels;

public record ProductDetail(
    int Id,
    string Name,
    decimal UnitPrice,
    int StockQuantity,
    string Barcode,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

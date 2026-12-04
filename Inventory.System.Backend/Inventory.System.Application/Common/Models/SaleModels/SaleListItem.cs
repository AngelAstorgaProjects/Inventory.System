namespace Inventory.System.Application.Common.Models.SaleModels;

// ItemCount is the number of units sold, not of items
public record SaleListItem(
    Guid Id,
    string SaleNumber,
    int UserId,
    string UserFullName,
    long ItemCount,
    decimal Total,
    DateTimeOffset CreatedAt);

namespace Inventory.System.Application.Common.Models.SaleModels;

// ItemCount is the number of units sold, not of items.
// SyncedAt is null for a sale registered online; then every mark is false. IsLate: it arrived after its shift closed.
public record SaleListItem(
    Guid Id,
    string SaleNumber,
    int UserId,
    string UserFullName,
    long ItemCount,
    decimal Total,
    DateTimeOffset CreatedAt,
    DateTimeOffset? SyncedAt,
    bool IsLate,
    bool HasPriceChange,
    bool HasInactiveProduct,
    bool SoldAtAdjusted);

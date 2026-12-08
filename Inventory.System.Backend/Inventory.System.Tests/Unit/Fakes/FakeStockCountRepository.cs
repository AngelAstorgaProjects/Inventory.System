using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Models.StockCountModels;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Domain.Entities;

namespace Inventory.System.Tests.Unit.Fakes;

// Stands in for the database: tests add the items of the single count that exists
public sealed class FakeStockCountRepository : IStockCountRepository
{
    public bool Exists { get; set; } = true;
    public List<StockCountDetailItem> Items { get; } = [];
    public List<StockCount> Created { get; } = [];
    public List<(Guid ItemId, int ResolvedBy, string Reason, Guid? MovementId)> Resolved { get; } = [];
    // Simulates an item that changed without a lock: resolve_stock_count_item answers FALSE
    public bool ItemChanged { get; set; }

    public StockCountDetailItem AddItem(int productId, int expected, int counted, DateTimeOffset? resolvedAt = null)
    {
        var item = new StockCountDetailItem(
            Guid.NewGuid(), productId, $"Producto {productId}", expected, counted, counted - expected, expected, resolvedAt, null, null, null);
        Items.Add(item);
        return item;
    }

    public Task<Guid> CreateStockCountAsync(StockCount stockCount)
    {
        Created.Add(stockCount);
        return Task.FromResult(Guid.NewGuid());
    }

    public Task<bool> LockStockCountAsync(Guid id) => Task.FromResult(Exists);

    public Task<IReadOnlyList<StockCountDetailItem>> GetStockCountItemsAsync(Guid stockCountId) =>
        Task.FromResult<IReadOnlyList<StockCountDetailItem>>(Items);

    public Task<bool> ResolveStockCountItemAsync(Guid itemId, int resolvedBy, string reason, Guid? stockMovementId)
    {
        if (ItemChanged) return Task.FromResult(false);
        Resolved.Add((itemId, resolvedBy, reason, stockMovementId));
        return Task.FromResult(true);
    }

    // Reading has no logic in the service; the integration tests cover it
    public Task<StockCountDetail?> GetStockCountByIdAsync(Guid id) => throw new NotSupportedException();

    public Task<PaginationResult<StockCountListItem>> GetPaginatedStockCountsAsync(StockCountPaginationFilters filters, CancellationToken ct) =>
        throw new NotSupportedException();
}

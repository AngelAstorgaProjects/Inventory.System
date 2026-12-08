namespace Inventory.System.Domain.Entities;

public class StockCount
{
    // A count can cover the whole catalog, unlike an entry or a sale: the register is closed, so no sale waits for its locks
    public const int MaxItems = 5_000;

    public int UserId { get; }
    public IReadOnlyList<StockCountItem> Items { get; }

    public StockCount(int userId, IReadOnlyList<StockCountItem> items)
    {
        if (items.Count is 0 or > MaxItems)
            throw new ArgumentException($"A count must have between 1 and {MaxItems} products.", nameof(items));

        if (items.Select(item => item.ProductId).Distinct().Count() != items.Count)
            throw new ArgumentException("A product cannot be repeated in a count.", nameof(items));

        UserId = userId;
        Items = items;
    }
}

namespace Inventory.System.Domain.Entities;

public class StockCountItem
{
    public int ProductId { get; }
    public int ExpectedStock { get; }
    public int CountedStock { get; }

    public StockCountItem(int productId, int expectedStock, int countedStock)
    {
        if (expectedStock < 0)
            throw new ArgumentOutOfRangeException(nameof(expectedStock), "Expected stock cannot be negative.");

        if (countedStock < 0)
            throw new ArgumentOutOfRangeException(nameof(countedStock), "Counted stock cannot be negative.");

        ProductId = productId;
        ExpectedStock = expectedStock;
        CountedStock = countedStock;
    }
}

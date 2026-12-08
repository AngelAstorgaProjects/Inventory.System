namespace Inventory.System.Domain.Entities;

public class StockCountItem
{
    public int ProductId { get; }
    // Negative when sales made offline took more than the stock
    public int ExpectedStock { get; }
    public int CountedStock { get; }

    public StockCountItem(int productId, int expectedStock, int countedStock)
    {
        if (countedStock < 0)
            throw new ArgumentOutOfRangeException(nameof(countedStock), "Counted stock cannot be negative.");

        ProductId = productId;
        ExpectedStock = expectedStock;
        CountedStock = countedStock;
    }
}

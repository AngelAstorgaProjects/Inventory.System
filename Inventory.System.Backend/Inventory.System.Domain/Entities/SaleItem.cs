namespace Inventory.System.Domain.Entities;

public class SaleItem
{
    public int ProductId { get; }
    public int Quantity { get; }
    // Price of the product when it was sold (RN-005), not its current price
    public decimal Price { get; }
    public decimal Subtotal => Quantity * Price;

    public SaleItem(int productId, int quantity, decimal price)
    {
        if (quantity is < StockMovement.QuantityMin or > StockMovement.QuantityMax)
            throw new ArgumentOutOfRangeException(nameof(quantity),
                $"Quantity must be between {StockMovement.QuantityMin} and {StockMovement.QuantityMax}.");

        CashShift.EnsureValidAmount(price, nameof(price));

        ProductId = productId;
        Quantity = quantity;
        Price = price;
    }
}

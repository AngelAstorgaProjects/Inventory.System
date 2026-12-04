using Inventory.System.Domain.Enums;

namespace Inventory.System.Domain.Entities;

public class Sale
{
    // Same limit as DECIMAL(10, 2) in sales
    public const decimal AmountMax = CashShift.AmountMax;
    // Each item locks a product row until the sale is saved, as the lines of an entry
    public const int MaxItems = StockMovement.EntryMaxLines;

    public int UserId { get; }
    public Guid CashShiftId { get; }
    public PaymentMethod PaymentMethod { get; } = PaymentMethod.Cash;
    public IReadOnlyList<SaleItem> Items { get; }
    public decimal Total { get; }
    public decimal AmountReceived { get; }
    public decimal Change => AmountReceived - Total;

    public Sale(int userId, Guid cashShiftId, IReadOnlyList<SaleItem> items, decimal amountReceived)
    {
        if (items.Count is 0 or > MaxItems)
            throw new ArgumentException($"A sale must have between 1 and {MaxItems} items.", nameof(items));

        // One item per product, so each product gets one movement in the sale
        if (items.Select(item => item.ProductId).Distinct().Count() != items.Count)
            throw new ArgumentException("A product cannot be repeated in a sale.", nameof(items));

        var total = TotalOf(items);
        CashShift.EnsureValidAmount(total, nameof(items));
        CashShift.EnsureValidAmount(amountReceived, nameof(amountReceived));

        if (amountReceived < total)
            throw new ArgumentException("The amount received must cover the total.", nameof(amountReceived));

        UserId = userId;
        CashShiftId = cashShiftId;
        Items = items;
        Total = total;
        AmountReceived = amountReceived;
    }

    // RN-006: total = sum of quantity × price of each item
    public static decimal TotalOf(IEnumerable<SaleItem> items) => items.Sum(item => item.Subtotal);
}

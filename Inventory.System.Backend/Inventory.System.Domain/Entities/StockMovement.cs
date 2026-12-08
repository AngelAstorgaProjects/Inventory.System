using Inventory.System.Domain.Enums;

namespace Inventory.System.Domain.Entities;

public class StockMovement
{
    public const int QuantityMin = 1;
    public const int QuantityMax = 9_999_999;
    public const int ReasonMaxLength = 500;
    // Lines of one entry or adjustment: each line locks a product row until all are saved
    public const int MaxLines = 100;

    public int ProductId { get; }
    public int UserId { get; }
    public StockMovementType Type { get; }
    public int PreviousStock { get; }
    public int NewStock { get; }
    public string? Reason { get; }
    // Set only on sale movements: the sale that took the stock out
    public Guid? SaleId { get; }

    private StockMovement(int productId, int userId, StockMovementType type, int previousStock, int newStock, string? reason,
        Guid? saleId = null)
    {
        // Only a sale made offline takes more than the stock (SaleService), and an entry may not cover it all.
        // An adjustment sets what is really there, which is never negative
        if (newStock < 0 && type is not (StockMovementType.Sale or StockMovementType.Entry))
            throw new ArgumentOutOfRangeException(nameof(newStock), "Stock cannot be negative.");

        if (newStock == previousStock)
            throw new ArgumentException("A movement must change the stock.", nameof(newStock));

        if (reason?.Length > ReasonMaxLength)
            throw new ArgumentException($"Reason cannot exceed {ReasonMaxLength} characters.", nameof(reason));

        ProductId = productId;
        UserId = userId;
        Type = type;
        PreviousStock = previousStock;
        NewStock = newStock;
        Reason = reason;
        SaleId = saleId;
    }

    public static StockMovement Entry(int productId, int userId, int previousStock, int quantity, string? reason)
    {
        if (quantity is < QuantityMin or > QuantityMax)
            throw new ArgumentOutOfRangeException(nameof(quantity), $"Quantity must be between {QuantityMin} and {QuantityMax}.");

        var trimmed = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        return new StockMovement(productId, userId, StockMovementType.Entry, previousStock, checked(previousStock + quantity), trimmed);
    }

    public static StockMovement Adjustment(int productId, int userId, int previousStock, int actualStock, string reason,
        bool isResolution = false)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Reason is required for an adjustment.", nameof(reason));

        var type = isResolution ? StockMovementType.Resolution : StockMovementType.Adjustment;
        return new StockMovement(productId, userId, type, previousStock, actualStock, reason.Trim());
    }

    public static StockMovement Sale(int productId, int userId, Guid saleId, int previousStock, int quantity)
    {
        if (quantity is < QuantityMin or > QuantityMax)
            throw new ArgumentOutOfRangeException(nameof(quantity), $"Quantity must be between {QuantityMin} and {QuantityMax}.");

        return new StockMovement(productId, userId, StockMovementType.Sale, previousStock, previousStock - quantity, null, saleId);
    }
}

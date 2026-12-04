using Inventory.System.Domain.Enums;

namespace Inventory.System.Domain.Entities;

public class StockMovement
{
    public const int QuantityMin = 1;
    public const int QuantityMax = 9_999_999;
    public const int ReasonMaxLength = 500;
    // Lines of one entry: each line locks a product row until the entry is saved
    public const int EntryMaxLines = 100;

    public int ProductId { get; }
    public int UserId { get; }
    public StockMovementType Type { get; }
    public int PreviousStock { get; }
    public int NewStock { get; }
    public string? Reason { get; }

    private StockMovement(int productId, int userId, StockMovementType type, int previousStock, int newStock, string? reason)
    {
        if (previousStock < 0)
            throw new ArgumentOutOfRangeException(nameof(previousStock), "Previous stock cannot be negative.");

        if (newStock < 0)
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
    }

    public static StockMovement Entry(int productId, int userId, int previousStock, int quantity, string? reason)
    {
        if (quantity is < QuantityMin or > QuantityMax)
            throw new ArgumentOutOfRangeException(nameof(quantity), $"Quantity must be between {QuantityMin} and {QuantityMax}.");

        var trimmed = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        return new StockMovement(productId, userId, StockMovementType.Entry, previousStock, checked(previousStock + quantity), trimmed);
    }

    public static StockMovement Adjustment(int productId, int userId, int previousStock, int actualStock, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Reason is required for an adjustment.", nameof(reason));

        return new StockMovement(productId, userId, StockMovementType.Adjustment, previousStock, actualStock, reason.Trim());
    }
}

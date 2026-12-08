namespace Inventory.System.Domain.Entities;

// What only a sale made without a connection has: when it was charged, and what an administrator should review
public record OfflineSaleInfo(DateTimeOffset SoldAt, bool SoldAtAdjusted, bool HasInactiveProduct)
{
    // The time comes from the clock of the device, which can be wrong. The sale was made in its shift, so it is moved
    // to the closest limit of the shift instead of being refused.
    public static (DateTimeOffset SoldAt, bool Adjusted) FitToShift(
        DateTimeOffset soldAt, DateTimeOffset openedAt, DateTimeOffset? closedAt, DateTimeOffset now)
    {
        var last = closedAt ?? now;
        if (soldAt < openedAt)
            return (openedAt, true);

        return soldAt > last ? (last, true) : (soldAt, false);
    }
}

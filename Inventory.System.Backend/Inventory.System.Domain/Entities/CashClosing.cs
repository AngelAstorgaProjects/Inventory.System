using Inventory.System.Domain.Enums;

namespace Inventory.System.Domain.Entities;

public class CashClosing
{
    public Guid CashShiftId { get; }
    public int UserId { get; }
    public decimal CountedCash { get; }
    public decimal ExpectedCash { get; }
    public decimal Difference => CountedCash - ExpectedCash;
    public CashClosingResult Result => ResultOf(Difference);

    public CashClosing(Guid cashShiftId, int userId, decimal countedCash, decimal expectedCash)
    {
        CashShift.EnsureValidAmount(countedCash, nameof(countedCash));

        if (expectedCash < 0)
            throw new ArgumentOutOfRangeException(nameof(expectedCash), "Expected cash cannot be negative.");

        CashShiftId = cashShiftId;
        UserId = userId;
        CountedCash = countedCash;
        ExpectedCash = expectedCash;
    }

    // RN-008: difference = counted − expected; zero is balanced, negative a shortage, positive a surplus
    public static CashClosingResult ResultOf(decimal difference) => difference switch
    {
        0 => CashClosingResult.Balanced,
        < 0 => CashClosingResult.Shortage,
        _ => CashClosingResult.Surplus
    };
}

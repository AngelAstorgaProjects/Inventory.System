namespace Inventory.System.Domain.Entities;

public class CashShift
{
    // Same limit as DECIMAL(10, 2) in cash_shifts and cash_closings
    public const decimal AmountMax = 99_999_999.99m;

    public int OpenedByUserId { get; }
    public decimal OpeningBalance { get; }

    public CashShift(int openedByUserId, decimal openingBalance)
    {
        EnsureValidAmount(openingBalance, nameof(openingBalance));

        OpenedByUserId = openedByUserId;
        OpeningBalance = openingBalance;
    }

    // RN-008: expected cash = opening balance + cash sales of the shift
    public static decimal ExpectedCash(decimal openingBalance, decimal cashSalesTotal) => openingBalance + cashSalesTotal;

    internal static void EnsureValidAmount(decimal amount, string paramName)
    {
        if (amount < 0)
            throw new ArgumentOutOfRangeException(paramName, "Amount cannot be negative.");

        if (amount > AmountMax)
            throw new ArgumentOutOfRangeException(paramName, $"Amount cannot exceed {AmountMax}.");

        if (decimal.Round(amount, 2) != amount)
            throw new ArgumentException("Amount cannot have more than two decimals.", paramName);
    }
}

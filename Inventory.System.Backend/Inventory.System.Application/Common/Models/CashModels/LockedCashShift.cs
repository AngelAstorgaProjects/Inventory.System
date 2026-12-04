namespace Inventory.System.Application.Common.Models.CashModels;

public record LockedCashShift(int OpenedByUserId, decimal OpeningBalance, bool IsClosed, decimal CashSalesTotal);

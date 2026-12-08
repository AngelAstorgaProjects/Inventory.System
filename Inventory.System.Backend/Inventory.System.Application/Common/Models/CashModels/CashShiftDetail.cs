using Inventory.System.Application.Common.Enums;
using Inventory.System.Domain.Entities;
using Inventory.System.Domain.Enums;

namespace Inventory.System.Application.Common.Models.CashModels;

// One shape for the open shift, the detail and each history row. Only CountedCash is stored;
// expected cash, difference and result are derived here, as the data model says.
public record CashShiftDetail(
    Guid Id,
    int OpenedByUserId,
    string OpenedByFullName,
    decimal OpeningBalance,
    DateTimeOffset OpenedAt,
    int SalesCount,
    decimal CashSalesTotal,
    decimal? CountedCash,
    string? ClosedByFullName,
    DateTimeOffset? ClosedAt,
    // Sales made offline that arrived after the closing. They are also in SalesCount and CashSalesTotal
    int LateSalesCount,
    decimal LateSalesTotal)
{
    public CashShiftStatus Status => ClosedAt is null ? CashShiftStatus.Open : CashShiftStatus.Closed;

    public decimal ExpectedCash => CashShift.ExpectedCash(OpeningBalance, CashSalesTotal);

    public decimal? Difference => CountedCash - ExpectedCash;

    public CashClosingResult? Result => Difference is { } difference ? CashClosing.ResultOf(difference) : null;
}

using Inventory.System.Domain.Enums;

namespace Inventory.System.Application.Common.Models.CashModels;

public record CashClosingSummary(
    Guid Id,
    Guid CashShiftId,
    decimal ExpectedCash,
    decimal CountedCash,
    decimal Difference,
    CashClosingResult Result);

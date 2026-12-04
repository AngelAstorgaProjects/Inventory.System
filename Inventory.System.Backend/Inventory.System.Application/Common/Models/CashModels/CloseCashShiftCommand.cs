namespace Inventory.System.Application.Common.Models.CashModels;

public record CloseCashShiftCommand(Guid CashShiftId, decimal CountedCash);

namespace Inventory.System.Application.Common.Models.CashModels;

// Either a shift or a period of sale dates (From inclusive, To exclusive)
public record CashCutFilters(Guid? CashShiftId, DateTimeOffset? From, DateTimeOffset? To);

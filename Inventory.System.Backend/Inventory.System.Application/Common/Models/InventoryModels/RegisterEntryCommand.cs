namespace Inventory.System.Application.Common.Models.InventoryModels;

public record EntryLine(int ProductId, int Quantity);

public record RegisterEntryCommand(IReadOnlyList<EntryLine> Lines, string? Reason);

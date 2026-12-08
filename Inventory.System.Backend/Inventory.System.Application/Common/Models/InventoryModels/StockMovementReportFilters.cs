using Inventory.System.Domain.Enums;

namespace Inventory.System.Application.Common.Models.InventoryModels;

// From inclusive, To exclusive. TimeZone is the one of the user: the file shows local dates.
public record StockMovementReportFilters(
    string? Search,
    StockMovementType? Type,
    DateTimeOffset From,
    DateTimeOffset To,
    TimeZoneInfo TimeZone);

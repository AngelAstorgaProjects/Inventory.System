namespace Inventory.System.Application.Common.Models.PaginationModels;

public class PaginationFilters
{
    public required int Page { get; init; }

    public required int PageSize { get; init; }

    public string? Search { get; init; }
}

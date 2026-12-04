namespace Inventory.System.Application.Common.Models.PaginationModels;

public record PaginationResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);

import type { SorterResult, TableCurrentDataSource, TablePaginationConfig } from "antd/es/table/interface";
import type { PaginationResult, SortDirection } from "../types/pagination.types";

// The API answers a page past the last one with no items (ADR-014): the list goes back to page 1.
export function isPastLastPage(page: PaginationResult<unknown>) {
  return page.items.length === 0 && page.page > 1;
}

// Turns a Table onChange into list filters. Sortable columns use the API orderBy value as their key.
export function tableChangeToFilters<TOrderBy extends string, T>(
  pagination: TablePaginationConfig,
  sorter: SorterResult<T> | SorterResult<T>[],
  extra: TableCurrentDataSource<T>,
) {
  const sort = Array.isArray(sorter) ? sorter[0] : sorter;
  const sorted = sort?.order ? sort : undefined;
  return {
    // A new order starts again at the first page
    page: extra.action === "sort" ? 1 : pagination.current,
    orderBy: sorted?.columnKey as TOrderBy | undefined,
    // String values instead of SortDirection.X: the node test runner cannot load TypeScript enums
    orderDirection: sorted && ((sorted.order === "descend" ? "Descending" : "Ascending") as SortDirection),
  };
}

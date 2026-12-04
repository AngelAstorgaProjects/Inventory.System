export type PaginationResult<T> = {
  items: T[];
  page: number;
  pageSize: number;
  total: number;
};

export type PaginationFilters = {
  page: number;
  pageSize: number;
  search?: string;
};

export enum SortDirection {
  Ascending = "Ascending",
  Descending = "Descending",
}

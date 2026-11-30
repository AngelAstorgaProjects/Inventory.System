export type PaginationResult<T> = {
  items: T[];
  page: number;
  pageSize: number;
  total: number;
};

export type PaginationFilters<T> = {
  page: number;
  pageSize: number;
  search?: string;
  extraFilters?: T;
};

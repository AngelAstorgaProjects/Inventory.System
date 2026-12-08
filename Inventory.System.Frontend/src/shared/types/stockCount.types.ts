import type { PaginationFilters } from "./pagination.types";

// from and to are local calendar days (YYYY-MM-DD); the API call turns them into instants.
export type StockCountFilters = PaginationFilters & {
  hasPending: boolean | null;
  from?: string;
  to?: string;
};

export type StockCountListItem = {
  id: string;
  userFullName: string;
  createdAt: string;
  productsCount: number;
  differencesCount: number;
  pendingCount: number;
};

// difference is countedStock - expectedStock. resolvedAt is null while a difference is pending, and always when there is none.
export type StockCountItem = {
  id: string;
  productId: number;
  productName: string;
  expectedStock: number;
  countedStock: number;
  difference: number;
  currentStock: number;
  resolvedAt: string | null;
  resolvedByFullName: string | null;
  resolutionReason: string | null;
  stockMovementId: string | null;
};

export type StockCountDetail = {
  id: string;
  userFullName: string;
  createdAt: string;
  items: StockCountItem[];
};

export type RegisterStockCountRequest = {
  lines: { productId: number; countedStock: number }[];
};

// A null actualStock resolves the difference without an adjustment.
export type ResolveStockCountRequest = {
  lines: { productId: number; actualStock: number | null }[];
  reason: string;
};

export type CreatedStockCountResponse = {
  id: string;
};

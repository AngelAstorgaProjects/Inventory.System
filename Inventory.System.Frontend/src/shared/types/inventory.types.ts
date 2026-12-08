import type { PaginationFilters, SortDirection } from "./pagination.types";

// Values must match the StockMovementType enum of the API.
export enum StockMovementType {
  Entry = "Entry",
  Adjustment = "Adjustment",
  Sale = "Sale",
  Resolution = "Resolution",
}

// Values must match the StockMovementOrderBy enum of the API.
export enum StockMovementOrderBy {
  CreatedAt = "CreatedAt",
  ProductName = "ProductName",
}

// from and to are local calendar days (YYYY-MM-DD); the API call turns them into instants.
export type StockMovementFilters = PaginationFilters & {
  type: StockMovementType | null;
  productId?: number;
  from?: string;
  to?: string;
  orderBy?: StockMovementOrderBy;
  orderDirection?: SortDirection;
};

export type StockMovementListItem = {
  id: string;
  productId: number;
  productName: string;
  type: StockMovementType;
  quantity: number;
  previousStock: number;
  newStock: number;
  reason: string | null;
  userFullName: string;
  createdAt: string;
  // The count whose difference this adjustment resolved
  stockCountId: string | null;
};

export type StockMovementDetail = Omit<StockMovementListItem, "stockCountId"> & {
  saleId: string | null;
};

export type EntryLineRequest = {
  productId: number;
  quantity: number;
};

export type RegisterEntryRequest = {
  lines: EntryLineRequest[];
  reason?: string;
};

export type AdjustmentLineRequest = {
  productId: number;
  actualStock: number;
};

export type AdjustStockRequest = {
  lines: AdjustmentLineRequest[];
  reason: string;
};

export type CreatedStockMovementsResponse = {
  ids: string[];
};

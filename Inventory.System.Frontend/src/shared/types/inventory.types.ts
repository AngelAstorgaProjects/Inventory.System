import type { PaginationFilters, SortDirection } from "./pagination.types";

// Values must match the StockMovementType enum of the API.
export enum StockMovementType {
  Entry = "Entry",
  Adjustment = "Adjustment",
  Sale = "Sale",
}

// Values must match the StockMovementOrderBy enum of the API.
export enum StockMovementOrderBy {
  CreatedAt = "CreatedAt",
  ProductName = "ProductName",
}

// from and to are local calendar days (YYYY-MM-DD); the API call turns them into instants.
export type StockMovementFilters = PaginationFilters & {
  type: StockMovementType | null;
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
};

export type StockMovementDetail = StockMovementListItem & {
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

export type AdjustStockRequest = {
  productId: number;
  actualStock: number;
  reason: string;
};

export type CreatedStockMovementResponse = {
  id: string;
};

export type CreatedStockMovementsResponse = {
  ids: string[];
};

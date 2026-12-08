import type { PaginationFilters, SortDirection } from "./pagination.types";

// Values must match the CashShiftStatus enum of the API.
export enum CashShiftStatus {
  Open = "Open",
  Closed = "Closed",
}

// Values must match the CashClosingResult enum of the API.
export enum CashClosingResult {
  Balanced = "Balanced",
  Shortage = "Shortage",
  Surplus = "Surplus",
}

// Values must match the CashShiftOrderBy enum of the API.
export enum CashShiftOrderBy {
  OpenedAt = "OpenedAt",
}

// from and to are local calendar days (YYYY-MM-DD) of the opening; the API call turns them into instants.
export type CashShiftFilters = PaginationFilters & {
  status: CashShiftStatus | null;
  from?: string;
  to?: string;
  orderBy?: CashShiftOrderBy;
  orderDirection?: SortDirection;
};

// The open shift, the detail and each history row share this shape.
// difference and result are null while the shift is open.
// Late sales were made offline and arrived after the closing; they are also in salesCount and cashSalesTotal.
export type CashShift = {
  id: string;
  openedByUserId: number;
  openedByFullName: string;
  openingBalance: number;
  openedAt: string;
  salesCount: number;
  cashSalesTotal: number;
  countedCash: number | null;
  closedByFullName: string | null;
  closedAt: string | null;
  lateSalesCount: number;
  lateSalesTotal: number;
  status: CashShiftStatus;
  expectedCash: number;
  difference: number | null;
  result: CashClosingResult | null;
};

export type OpenCashShiftRequest = {
  openingBalance: number;
};

export type CloseCashShiftRequest = {
  countedCash: number;
};

export type CreatedCashShiftResponse = {
  id: string;
};

export type CashClosingSummary = {
  id: string;
  cashShiftId: string;
  expectedCash: number;
  countedCash: number;
  difference: number;
  result: CashClosingResult;
};

// A cut is of one shift or of a period of sale days (local YYYY-MM-DD), never both.
export type CashCutFilters = { shiftId: string } | { from: string; to: string };

export type CashCutProduct = {
  productId: number;
  productName: string;
  quantity: number;
  amount: number;
};

export type CashCut = {
  products: CashCutProduct[];
  total: number;
};

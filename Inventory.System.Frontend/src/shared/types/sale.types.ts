import type { PaginationFilters, SortDirection } from "./pagination.types";

// Values must match the PaymentMethod enum of the API.
export enum PaymentMethod {
  Cash = "Cash",
}

// Values must match the SaleOrderBy enum of the API.
export enum SaleOrderBy {
  CreatedAt = "CreatedAt",
  Total = "Total",
}

// from and to are local calendar days (YYYY-MM-DD); the API call turns them into instants.
export type SaleFilters = PaginationFilters & {
  userId: number | null;
  from?: string;
  to?: string;
  orderBy?: SaleOrderBy;
  orderDirection?: SortDirection;
};

// What an administrator should review of a sale made without a connection.
// syncedAt is null, and every mark false, for a sale registered online. isLate: it arrived after its shift closed.
export type SaleMarks = {
  syncedAt: string | null;
  isLate: boolean;
  hasPriceChange: boolean;
  hasInactiveProduct: boolean;
  soldAtAdjusted: boolean;
};

// itemCount is the number of units sold
export type SaleListItem = SaleMarks & {
  id: string;
  saleNumber: string;
  userId: number;
  userFullName: string;
  itemCount: number;
  total: number;
  createdAt: string;
};

// Each item with the sale movement it generated. catalogPrice is the price when an offline sale arrived, null online.
export type SaleDetailItem = {
  productId: number;
  productName: string;
  quantity: number;
  price: number;
  catalogPrice: number | null;
  subtotal: number;
  stockMovementId: string | null;
  previousStock: number | null;
  newStock: number | null;
};

export type SaleDetail = SaleMarks & {
  id: string;
  saleNumber: string;
  userId: number;
  userFullName: string;
  cashShiftId: string;
  paymentMethod: PaymentMethod;
  total: number;
  amountReceived: number;
  change: number;
  createdAt: string;
  items: SaleDetailItem[];
};

export type SaleItemRequest = {
  productId: number;
  quantity: number;
};

// No prices: the API charges the price of each product. expectedTotal is the total shown when charging.
// id is made here: the same sale sent twice is registered once.
export type RegisterSaleRequest = {
  id: string;
  items: SaleItemRequest[];
  expectedTotal: number;
  amountReceived: number;
};

export type RegisteredSale = {
  id: string;
  saleNumber: string;
  total: number;
  amountReceived: number;
  change: number;
};

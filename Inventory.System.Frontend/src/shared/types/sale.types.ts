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

// itemCount is the number of units sold
export type SaleListItem = {
  id: string;
  saleNumber: string;
  userId: number;
  userFullName: string;
  itemCount: number;
  total: number;
  createdAt: string;
};

// Each item with the sale movement it generated
export type SaleDetailItem = {
  productId: number;
  productName: string;
  quantity: number;
  price: number;
  subtotal: number;
  stockMovementId: string | null;
  previousStock: number | null;
  newStock: number | null;
};

export type SaleDetail = {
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

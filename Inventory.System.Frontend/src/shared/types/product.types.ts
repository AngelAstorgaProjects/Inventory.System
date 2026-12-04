import type { PaginationFilters, SortDirection } from "./pagination.types";

// Values must match the ProductOrderBy enum of the API.
export enum ProductOrderBy {
  Name = "Name",
  UnitPrice = "UnitPrice",
  StockQuantity = "StockQuantity",
}

export type ProductFilters = PaginationFilters & {
  isActive: boolean | null;
  orderBy?: ProductOrderBy;
  orderDirection?: SortDirection;
};

export type ProductListItem = {
  id: number;
  name: string;
  unitPrice: number;
  stockQuantity: number;
  barcode: string;
  isActive: boolean;
};

export type ProductDetail = ProductListItem & {
  createdAt: string;
  updatedAt: string;
};

export type SaveProductRequest = {
  name: string;
  unitPrice: number;
  barcode: string;
};

export type CreatedProductResponse = {
  id: number;
};

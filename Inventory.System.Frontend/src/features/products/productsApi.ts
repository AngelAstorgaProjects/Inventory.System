import { apiRequest, jsonBody, toQueryString } from "../../shared/api/apiRequest.ts";
import type { PaginationResult } from "../../shared/types/pagination.types";
import type {
  CreatedProductResponse,
  ProductDetail,
  ProductFilters,
  ProductListItem,
  SaveProductRequest,
} from "../../shared/types/product.types";

const products = "/api/products";

export function getProducts(filters: ProductFilters, signal?: AbortSignal) {
  return apiRequest<PaginationResult<ProductListItem>>(products + toQueryString(filters), { signal });
}

export function getProduct(id: number) {
  return apiRequest<ProductDetail>(`${products}/${id}`);
}

export function createProduct(product: SaveProductRequest) {
  return apiRequest<CreatedProductResponse>(products, jsonBody("POST", product));
}

export function updateProduct(id: number, product: SaveProductRequest) {
  return apiRequest<void>(`${products}/${id}`, jsonBody("PUT", product));
}

export function setProductStatus(id: number, isActive: boolean) {
  return apiRequest<void>(`${products}/${id}/status`, jsonBody("PATCH", { isActive }));
}

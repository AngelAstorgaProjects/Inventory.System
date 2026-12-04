import { apiRequest, jsonBody, toQueryString } from "../../shared/api/apiRequest.ts";
import type { PaginationResult } from "../../shared/types/pagination.types";
import type { RegisteredSale, RegisterSaleRequest, SaleDetail, SaleFilters, SaleListItem } from "../../shared/types/sale.types";
import { toInstantRange } from "../../shared/utils/dateRange.ts";

const sales = "/api/sales";

export function registerSale(sale: RegisterSaleRequest) {
  return apiRequest<RegisteredSale>(sales, jsonBody("POST", sale));
}

export function getSales({ from, to, ...filters }: SaleFilters, signal?: AbortSignal) {
  return apiRequest<PaginationResult<SaleListItem>>(sales + toQueryString({ ...filters, ...toInstantRange({ from, to }) }), { signal });
}

export function getSale(id: string) {
  return apiRequest<SaleDetail>(`${sales}/${id}`);
}

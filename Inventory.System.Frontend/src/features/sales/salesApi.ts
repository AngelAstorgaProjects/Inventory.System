import { apiRequest, jsonBody, toQueryString } from "../../shared/api/apiRequest.ts";
import type { PaginationResult } from "../../shared/types/pagination.types";
import type { RegisteredSale, RegisterSaleRequest, SaleDetail, SaleFilters, SaleListItem } from "../../shared/types/sale.types";
import { toInstantRange } from "../../shared/utils/dateRange.ts";
import type { PendingSale } from "../offline/offlineDb.ts";

const sales = "/api/sales";
export const scansPath = `${sales}/scans`;

export function registerSale(sale: RegisterSaleRequest) {
  return apiRequest<RegisteredSale>(sales, jsonBody("POST", sale));
}

// A sale already charged without a connection. Safe to repeat: the API registers each id once.
export function registerOfflineSale({ id, cashShiftId, sellerUserId, soldAt, amountReceived, items }: PendingSale) {
  return apiRequest<RegisteredSale>(
    `${sales}/offline`,
    jsonBody("POST", {
      id,
      cashShiftId,
      sellerUserId,
      soldAt,
      amountReceived,
      items: items.map(({ productId, quantity, unitPrice }) => ({ productId, quantity, unitPrice })),
    }),
  );
}

export function getSales({ from, to, ...filters }: SaleFilters, signal?: AbortSignal) {
  return apiRequest<PaginationResult<SaleListItem>>(sales + toQueryString({ ...filters, ...toInstantRange({ from, to }) }), { signal });
}

export function getSale(id: string) {
  return apiRequest<SaleDetail>(`${sales}/${id}`);
}

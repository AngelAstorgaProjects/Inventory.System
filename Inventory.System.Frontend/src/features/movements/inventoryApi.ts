import { apiDownload, apiRequest, jsonBody, toQueryString } from "../../shared/api/apiRequest.ts";
import type {
  AdjustStockRequest,
  CreatedStockMovementsResponse,
  RegisterEntryRequest,
  StockMovementDetail,
  StockMovementFilters,
  StockMovementListItem,
} from "../../shared/types/inventory.types";
import type { PaginationResult } from "../../shared/types/pagination.types";
import { toInstantRange } from "../../shared/utils/dateRange.ts";

const inventory = "/api/inventory";

export function toMovementQuery({ from, to, ...filters }: StockMovementFilters) {
  return { ...filters, ...toInstantRange({ from, to }) };
}

export function getStockMovements(filters: StockMovementFilters, signal?: AbortSignal) {
  return apiRequest<PaginationResult<StockMovementListItem>>(
    `${inventory}/movements` + toQueryString(toMovementQuery(filters)),
    { signal },
  );
}

// Every movement that matches the filters of the list, whatever page it shows. The API requires from and to.
export function exportStockMovements({ search, type, from, to }: StockMovementFilters) {
  const { timeZone } = Intl.DateTimeFormat().resolvedOptions();
  return apiDownload(
    `${inventory}/movements/export` + toQueryString({ search, type, ...toInstantRange({ from, to }), timeZone }),
  );
}

export function getStockMovement(id: string) {
  return apiRequest<StockMovementDetail>(`${inventory}/movements/${id}`);
}

export function registerEntry(entry: RegisterEntryRequest) {
  return apiRequest<CreatedStockMovementsResponse>(`${inventory}/entries`, jsonBody("POST", entry));
}

export function adjustStock(adjustment: AdjustStockRequest) {
  return apiRequest<CreatedStockMovementsResponse>(`${inventory}/adjustments`, jsonBody("POST", adjustment));
}

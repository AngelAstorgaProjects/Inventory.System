import { apiRequest, jsonBody, toQueryString } from "../../shared/api/apiRequest.ts";
import type {
  AdjustStockRequest,
  CreatedStockMovementResponse,
  CreatedStockMovementsResponse,
  RegisterEntryRequest,
  StockMovementDetail,
  StockMovementFilters,
  StockMovementListItem,
} from "../../shared/types/inventory.types";
import type { PaginationResult } from "../../shared/types/pagination.types";

const inventory = "/api/inventory";

function startOfDay(day: string, addDays = 0) {
  const [year, month, date] = day.split("-").map(Number);
  return new Date(year, month - 1, date + addDays).toISOString();
}

// The API takes "to" as exclusive, so the last day is sent as the start of the next one.
export function toMovementQuery({ from, to, ...filters }: StockMovementFilters) {
  return { ...filters, from: from && startOfDay(from), to: to && startOfDay(to, 1) };
}

export function getStockMovements(filters: StockMovementFilters, signal?: AbortSignal) {
  return apiRequest<PaginationResult<StockMovementListItem>>(
    `${inventory}/movements` + toQueryString(toMovementQuery(filters)),
    { signal },
  );
}

export function getStockMovement(id: string) {
  return apiRequest<StockMovementDetail>(`${inventory}/movements/${id}`);
}

export function registerEntry(entry: RegisterEntryRequest) {
  return apiRequest<CreatedStockMovementsResponse>(`${inventory}/entries`, jsonBody("POST", entry));
}

export function adjustStock(adjustment: AdjustStockRequest) {
  return apiRequest<CreatedStockMovementResponse>(`${inventory}/adjustments`, jsonBody("POST", adjustment));
}

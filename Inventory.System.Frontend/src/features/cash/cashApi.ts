import { ApiError, apiRequest, jsonBody, toQueryString } from "../../shared/api/apiRequest.ts";
import type {
  CashClosingSummary,
  CashCut,
  CashCutFilters,
  CashShift,
  CashShiftFilters,
  CloseCashShiftRequest,
  CreatedCashShiftResponse,
  OpenCashShiftRequest,
} from "../../shared/types/cash.types";
import type { PaginationResult } from "../../shared/types/pagination.types";
import { toInstantRange } from "../../shared/utils/dateRange.ts";

const cash = "/api/cash";

export const noOpenShiftCode = "cash.no_open_shift";

// No open shift is a state of the register, not an error: it resolves to null.
export async function getOpenCashShift() {
  try {
    return await apiRequest<CashShift>(`${cash}/shifts/open`);
  } catch (error) {
    if (error instanceof ApiError && error.code === noOpenShiftCode) return null;
    throw error;
  }
}

export function openCashShift(request: OpenCashShiftRequest) {
  return apiRequest<CreatedCashShiftResponse>(`${cash}/shifts`, jsonBody("POST", request));
}

export function closeCashShift(shiftId: string, request: CloseCashShiftRequest) {
  return apiRequest<CashClosingSummary>(`${cash}/shifts/${shiftId}/closing`, jsonBody("POST", request));
}

export function getCashShifts({ from, to, ...filters }: CashShiftFilters, signal?: AbortSignal) {
  return apiRequest<PaginationResult<CashShift>>(
    `${cash}/shifts` + toQueryString({ ...filters, ...toInstantRange({ from, to }) }),
    { signal },
  );
}

export function getCashShift(id: string) {
  return apiRequest<CashShift>(`${cash}/shifts/${id}`);
}

export function getCashCut(filters: CashCutFilters, signal?: AbortSignal) {
  const query = "shiftId" in filters ? { shiftId: filters.shiftId } : toInstantRange(filters);
  return apiRequest<CashCut>(`${cash}/cut` + toQueryString(query), { signal });
}

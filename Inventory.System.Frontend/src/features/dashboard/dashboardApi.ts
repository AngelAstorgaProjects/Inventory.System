import { apiRequest, toQueryString } from "../../shared/api/apiRequest.ts";
import type { DashboardSummary } from "../../shared/types/dashboard.types";

// The API needs the time zone to know when each day starts
export function getDashboardSummary(signal?: AbortSignal) {
  const { timeZone } = Intl.DateTimeFormat().resolvedOptions();
  return apiRequest<DashboardSummary>("/api/dashboard" + toQueryString({ timeZone }), { signal });
}

import { apiRequest, jsonBody } from "../../shared/api/apiRequest.ts";
import type { PaginationFilters, PaginationResult } from "../../shared/types/pagination.types";
import type { ReportFrequency, ReportSchedule } from "../../shared/types/report.types";

const schedules = "/api/report-schedules";

// The API needs the time zone to know when each period starts
function scheduleBody(frequency: ReportFrequency) {
  const { timeZone } = Intl.DateTimeFormat().resolvedOptions();
  return { frequency, timeZone };
}

// There is at most one schedule per frequency, so the API does not paginate: they are always one page
export async function getReportSchedules(
  { pageSize }: PaginationFilters,
  signal?: AbortSignal,
): Promise<PaginationResult<ReportSchedule>> {
  const items = await apiRequest<ReportSchedule[]>(schedules, { signal });
  return { items, page: 1, pageSize, total: items.length };
}

export function createReportSchedule(frequency: ReportFrequency) {
  return apiRequest<{ id: string }>(schedules, jsonBody("POST", scheduleBody(frequency)));
}

export function updateReportSchedule(id: string, frequency: ReportFrequency) {
  return apiRequest<void>(`${schedules}/${id}`, jsonBody("PUT", scheduleBody(frequency)));
}

export function setReportScheduleStatus(id: string, isActive: boolean) {
  return apiRequest<void>(`${schedules}/${id}/status`, jsonBody("PATCH", { isActive }));
}

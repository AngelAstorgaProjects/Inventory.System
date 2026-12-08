import type { ReportSchedule } from "../../shared/types/report.types";

// Only the day: the reports go out early in the morning, at no exact time
export function nextRunText({ isActive, nextRunAt, timeZone }: ReportSchedule) {
  if (!isActive) return "—";
  return new Intl.DateTimeFormat("es-MX", { day: "2-digit", month: "2-digit", year: "numeric", timeZone }).format(new Date(nextRunAt));
}

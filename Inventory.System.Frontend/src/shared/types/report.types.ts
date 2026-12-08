// Values must match the ReportFrequency enum of the API.
export type ReportFrequency = "Daily" | "Weekly" | "Monthly";

export type ReportSchedule = {
  id: string;
  frequency: ReportFrequency;
  timeZone: string;
  isActive: boolean;
  nextRunAt: string;
  // Both null when the last run succeeded or there has been none
  lastFailedAt: string | null;
  lastError: string | null;
};

function startOfDay(day: string, addDays = 0) {
  const [year, month, date] = day.split("-").map(Number);
  return new Date(year, month - 1, date + addDays).toISOString();
}

// from and to are local calendar days (YYYY-MM-DD). The API takes "to" as exclusive,
// so the last day is sent as the start of the next one.
export function toInstantRange({ from, to }: { from?: string; to?: string }) {
  return { from: from && startOfDay(from), to: to && startOfDay(to, 1) };
}

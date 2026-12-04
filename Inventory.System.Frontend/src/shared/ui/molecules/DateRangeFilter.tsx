import type { ChangeEvent } from "react";
import { Input } from "antd";

type DateRange = { from?: string; to?: string };

// Two native day inputs (YYYY-MM-DD); an empty one leaves that end of the range open.
export function DateRangeFilter({ from, to, onChange }: DateRange & { onChange: (range: DateRange) => void }) {
  return (
    <div className="date-range-filter">
      <div className="date-field">
        <label htmlFor="date-range-from">Desde</label>
        <Input
          id="date-range-from"
          type="date"
          value={from ?? ""}
          max={to}
          onChange={(event: ChangeEvent<HTMLInputElement>) => onChange({ from: event.target.value || undefined, to })}
        />
      </div>
      <div className="date-field">
        <label htmlFor="date-range-to">Hasta</label>
        <Input
          id="date-range-to"
          type="date"
          value={to ?? ""}
          min={from}
          onChange={(event: ChangeEvent<HTMLInputElement>) => onChange({ from, to: event.target.value || undefined })}
        />
      </div>
    </div>
  );
}

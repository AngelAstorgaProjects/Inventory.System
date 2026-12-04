import { CashShiftStatus } from "../../types/cash.types";
import { AppSelect } from "./AppSelect";

type StatusKey = "all" | CashShiftStatus;

// "all" maps to null, the value the API expects for status when it should not filter.
const options: { label: string; value: StatusKey }[] = [
  { label: "Todos los turnos", value: "all" },
  { label: "Abiertos", value: CashShiftStatus.Open },
  { label: "Cerrados", value: CashShiftStatus.Closed },
];

export function CashShiftStatusFilter({
  value,
  onChange,
}: {
  value: CashShiftStatus | null;
  onChange: (value: CashShiftStatus | null) => void;
}) {
  return (
    <AppSelect<StatusKey>
      ariaLabel="Filtrar por estado del turno"
      options={options}
      value={value ?? "all"}
      onChange={(selected) => onChange(selected === "all" ? null : selected)}
    />
  );
}

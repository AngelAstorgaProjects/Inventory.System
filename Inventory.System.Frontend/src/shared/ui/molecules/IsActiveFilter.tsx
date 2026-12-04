import { AppSelect } from "./AppSelect";

type StatusKey = "all" | "active" | "inactive";

// null means "all", the value the API expects for isActive when it should not filter.
const isActiveByKey: Record<StatusKey, boolean | null> = { all: null, active: true, inactive: false };

const options: { label: string; value: StatusKey }[] = [
  { label: "Todos los estados", value: "all" },
  { label: "Activos", value: "active" },
  { label: "Inactivos", value: "inactive" },
];

export function IsActiveFilter({ value, onChange }: { value: boolean | null; onChange: (value: boolean | null) => void }) {
  const key: StatusKey = value === null ? "all" : value ? "active" : "inactive";

  return (
    <AppSelect<StatusKey>
      ariaLabel="Filtrar por estado"
      options={options}
      value={key}
      onChange={(selected) => onChange(isActiveByKey[selected])}
    />
  );
}

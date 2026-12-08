import { AppSelect } from "./AppSelect";

type PendingKey = "all" | "pending" | "done";

// null means "all", the value the API expects for hasPending when it should not filter.
const hasPendingByKey: Record<PendingKey, boolean | null> = { all: null, pending: true, done: false };

const options: { label: string; value: PendingKey }[] = [
  { label: "Todos los conteos", value: "all" },
  { label: "Con pendientes", value: "pending" },
  { label: "Sin pendientes", value: "done" },
];

export function PendingFilter({ value, onChange }: { value: boolean | null; onChange: (value: boolean | null) => void }) {
  const key: PendingKey = value === null ? "all" : value ? "pending" : "done";

  return (
    <AppSelect<PendingKey>
      ariaLabel="Filtrar por diferencias pendientes"
      options={options}
      value={key}
      onChange={(selected) => onChange(hasPendingByKey[selected])}
    />
  );
}

import { MOVEMENT_TYPE_LABELS } from "../../constants/movement.labels";
import { StockMovementType } from "../../types/inventory.types";
import { AppSelect } from "./AppSelect";

type TypeKey = "all" | StockMovementType;

// "all" maps to null, the value the API expects for type when it should not filter.
const options: { label: string; value: TypeKey }[] = [
  { label: "Todos los tipos", value: "all" },
  ...Object.values(StockMovementType).map((type) => ({ label: MOVEMENT_TYPE_LABELS[type], value: type })),
];

export function MovementTypeFilter({
  value,
  onChange,
}: {
  value: StockMovementType | null;
  onChange: (value: StockMovementType | null) => void;
}) {
  return (
    <AppSelect<TypeKey>
      ariaLabel="Filtrar por tipo de movimiento"
      options={options}
      value={value ?? "all"}
      onChange={(selected) => onChange(selected === "all" ? null : selected)}
    />
  );
}

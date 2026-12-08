import { MOVEMENT_TYPE_LABELS } from "../../../shared/constants/movement.labels";
import type { StockMovementType } from "../../../shared/types/inventory.types";

const typeTones: Record<StockMovementType, string> = {
  Entry: "positive",
  Adjustment: "adjustment",
  Sale: "",
  Resolution: "adjustment",
} as Record<StockMovementType, string>;

export function MovementType({ type }: { type: StockMovementType }) {
  return <span className={`movement-type ${typeTones[type]}`}>{MOVEMENT_TYPE_LABELS[type]}</span>;
}

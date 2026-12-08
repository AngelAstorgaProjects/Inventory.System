import type { StockMovementType } from "../types/inventory.types";

// Keys are the StockMovementType values; plain strings so the node test runner can load this file.
export const MOVEMENT_TYPE_LABELS: Record<StockMovementType, string> = {
  Entry: "Entrada",
  Adjustment: "Ajuste",
  Sale: "Venta",
  Resolution: "Resolución",
} as Record<StockMovementType, string>;

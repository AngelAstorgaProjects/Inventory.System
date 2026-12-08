import type { Rule } from "antd/es/form";
import type { AdjustStockRequest, RegisterEntryRequest } from "../../../shared/types/inventory.types";
import type { ProductListItem } from "../../../shared/types/product.types";

// Same limits as the StockMovement entity in the API.
export const quantityMin = 1;
export const quantityMax = 9_999_999;
export const reasonMaxLength = 500;
export const maxLines = 100;

// productName is only shown in the form; it is not sent.
export type EntryFormLine = { productId: number; productName: string; quantity: number };
export type EntryFormValues = { lines: EntryFormLine[]; reason?: string };
// recordedStock is only shown and compared in the form; actualStock is empty until it is typed.
export type AdjustmentFormLine = { productId: number; productName: string; recordedStock: number; actualStock?: number };
export type AdjustmentFormValues = { lines: AdjustmentFormLine[]; reason: string };

// A product already in the entry gets one more unit instead of a second line.
export function addEntryLine(lines: EntryFormLine[] = [], product: Pick<ProductListItem, "id" | "name">): EntryFormLine[] {
  const existing = lines.find((line) => line.productId === product.id);
  if (!existing) return [...lines, { productId: product.id, productName: product.name, quantity: 1 }];
  return lines.map((line) => (line === existing ? { ...line, quantity: Math.min(line.quantity + 1, quantityMax) } : line));
}

export function toEntryRequest({ lines, reason }: EntryFormValues): RegisterEntryRequest {
  const request: RegisterEntryRequest = { lines: lines.map(({ productId, quantity }) => ({ productId, quantity })) };
  if (reason?.trim()) request.reason = reason;
  return request;
}

// A product already in the adjustment keeps its line and what was typed in it.
export function addAdjustmentLine(
  lines: AdjustmentFormLine[] = [],
  product: Pick<ProductListItem, "id" | "name" | "stockQuantity">,
): AdjustmentFormLine[] {
  if (lines.some((line) => line.productId === product.id)) return lines;
  return [...lines, { productId: product.id, productName: product.name, recordedStock: product.stockQuantity }];
}

// The form rules require every actualStock before this runs
export function toAdjustmentRequest({ lines, reason }: AdjustmentFormValues): AdjustStockRequest {
  return { lines: lines.map(({ productId, actualStock }) => ({ productId, actualStock: actualStock! })), reason };
}

const reasonLength: Rule = { max: reasonMaxLength, message: `El motivo admite máximo ${reasonMaxLength} caracteres.` };

// Form.List takes only validator rules
export const linesRules = [
  {
    validator: async (_: unknown, lines?: unknown[]) => {
      if (!lines?.length) throw new Error("Agrega al menos un producto.");
      if (lines.length > maxLines) throw new Error(`Se admiten máximo ${maxLines} productos a la vez.`);
    },
  },
];

export const movementFormRules: Record<"quantity" | "entryReason" | "actualStock" | "adjustmentReason", Rule[]> = {
  quantity: [
    { required: true, message: "Escribe la cantidad." },
    {
      type: "integer",
      min: quantityMin,
      max: quantityMax,
      message: `La cantidad debe ser un entero entre ${quantityMin} y ${quantityMax.toLocaleString("es-MX")}.`,
    },
  ],
  entryReason: [reasonLength],
  actualStock: [
    { required: true, message: "Escribe la cantidad real." },
    { type: "integer", min: 0, message: "La cantidad real debe ser un entero mayor o igual a cero." },
  ],
  adjustmentReason: [{ required: true, whitespace: true, message: "Escribe el motivo del ajuste." }, reasonLength],
};

export const movementFormText = {
  entryTitle: "Registrar entrada",
  entryButton: "Registrar entrada",
  entryRegistered: "Entrada registrada. Existencias actualizadas.",
  adjustmentTitle: "Ajustar existencias",
  adjustmentButton: "Ajustar existencias",
  adjusted: "Existencias ajustadas.",
  pickerPlaceholder: "Busca un producto activo por nombre o código",
  scanNotFound: "No hay un producto activo con ese código de barras.",
  emptyLines: "Agrega productos con el buscador o leyendo su código de barras.",
  recordedStock: (stock: number) => `Existencias registradas: ${stock} uds.`,
  sameStock: "La cantidad real es igual a las existencias registradas.",
  movementNote: "El movimiento guardará tu usuario, la fecha y las existencias anteriores.",
};

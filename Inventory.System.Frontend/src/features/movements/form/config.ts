import type { Rule } from "antd/es/form";
import type { RegisterEntryRequest } from "../../../shared/types/inventory.types";
import type { ProductListItem } from "../../../shared/types/product.types";

// Same limits as the StockMovement entity in the API.
export const quantityMin = 1;
export const quantityMax = 9_999_999;
export const reasonMaxLength = 500;
export const entryMaxLines = 100;

export const productInactiveCode = "inventory.product_inactive";
export const adjustmentWithoutChangeCode = "inventory.adjustment_without_change";

// productName is only shown in the form; it is not sent.
export type EntryFormLine = { productId: number; productName: string; quantity: number };
export type EntryFormValues = { lines: EntryFormLine[]; reason?: string };
export type AdjustmentFormValues = { productId: number; actualStock: number; reason: string };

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

const reasonLength: Rule = { max: reasonMaxLength, message: `El motivo admite máximo ${reasonMaxLength} caracteres.` };

// Form.List takes only validator rules
export const entryLinesRules = [
  {
    validator: async (_: unknown, lines?: EntryFormLine[]) => {
      if (!lines?.length) throw new Error("Agrega al menos un producto.");
      if (lines.length > entryMaxLines) throw new Error(`Una entrada admite máximo ${entryMaxLines} productos.`);
    },
  },
];

export const movementFormRules: Record<"quantity" | "entryReason" | "productId" | "actualStock" | "adjustmentReason", Rule[]> = {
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
  productId: [{ required: true, message: "Elige un producto." }],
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

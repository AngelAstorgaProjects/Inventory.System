import type { ProductListItem } from "../../../shared/types/product.types";
import type { RegisterSaleRequest } from "../../../shared/types/sale.types";

// Same limits as the Sale, SaleItem and StockMovement entities in the API.
export const quantityMin = 1;
export const quantityMax = 9_999_999;
export const maxItems = 100;
export const amountMax = 99_999_999.99;

export const totalChangedCode = "sale.total_changed";
export const insufficientStockCode = "sale.insufficient_stock";

// Name, price and stock are what the screen knows; the API checks them again on save.
export type SaleLine = {
  productId: number;
  productName: string;
  unitPrice: number;
  stockQuantity: number;
  quantity: number;
};

// Cents keep the sums exact: 0.1 + 0.2 in floating point is not 0.3
const toCents = (amount: number) => Math.round(amount * 100);

export const lineSubtotal = (line: SaleLine) => (toCents(line.unitPrice) * line.quantity) / 100;

// Same rule as the API (RN-006): total = sum of quantity × price
export const saleTotal = (lines: Pick<SaleLine, "unitPrice" | "quantity">[]) =>
  lines.reduce((cents, line) => cents + toCents(line.unitPrice) * line.quantity, 0) / 100;

export const unitCount = (lines: SaleLine[]) => lines.reduce((units, line) => units + line.quantity, 0);

export const isValidQuantity = ({ quantity }: SaleLine) =>
  Number.isInteger(quantity) && quantity >= quantityMin && quantity <= quantityMax;

export const exceedsStock = (line: SaleLine) => line.quantity > line.stockQuantity;

// A product already in the sale gets one more unit instead of a second line.
export function addSaleLine(lines: SaleLine[], product: ProductListItem): SaleLine[] {
  const existing = lines.find((line) => line.productId === product.id);
  if (!existing) {
    const line = { productId: product.id, productName: product.name, unitPrice: product.unitPrice, stockQuantity: product.stockQuantity };
    return [...lines, { ...line, quantity: 1 }];
  }
  return lines.map((line) => (line === existing ? { ...line, quantity: Math.min(line.quantity + 1, quantityMax) } : line));
}

export function setLineQuantity(lines: SaleLine[], productId: number, quantity: number): SaleLine[] {
  return lines.map((line) => (line.productId === productId ? { ...line, quantity } : line));
}

export function removeSaleLine(lines: SaleLine[], productId: number): SaleLine[] {
  return lines.filter((line) => line.productId !== productId);
}

// Current name, price and stock from the API, after it refused the sale for a changed price or stock
export function refreshLines(lines: SaleLine[], products: ProductListItem[]): SaleLine[] {
  return lines.map((line) => {
    const product = products.find((item) => item.id === line.productId);
    return product
      ? { ...line, productName: product.name, unitPrice: product.unitPrice, stockQuantity: product.stockQuantity }
      : line;
  });
}

// null while the amount does not cover the total
export function changeOf(total: number, amountReceived: number) {
  const cents = toCents(amountReceived) - toCents(total);
  return cents < 0 ? null : cents / 100;
}

// Same rules as the API: lines from 1 to maxItems with valid quantities, and an amount of at most two decimals that covers the total
export function saleError(lines: SaleLine[], amountReceived: number | null): string | null {
  if (!lines.length) return "Agrega al menos un producto.";
  if (lines.length > maxItems) return `Una venta admite máximo ${maxItems} productos.`;
  if (!lines.every(isValidQuantity)) return saleText.invalidQuantity;
  const total = saleTotal(lines);
  if (total > amountMax) return "El total no puede pasar de $99,999,999.99.";
  if (amountReceived === null) return "Escribe el importe recibido.";
  if (amountReceived < 0 || amountReceived > amountMax) return "El importe recibido debe estar entre $0.00 y $99,999,999.99.";
  if (toCents(amountReceived) / 100 !== amountReceived) return "El importe recibido admite como máximo dos decimales.";
  if (changeOf(total, amountReceived) === null) return "El importe recibido no cubre el total.";
  return null;
}

export function toSaleRequest(id: string, lines: SaleLine[], amountReceived: number): RegisterSaleRequest {
  return {
    id,
    items: lines.map(({ productId, quantity }) => ({ productId, quantity })),
    expectedTotal: saleTotal(lines),
    amountReceived,
  };
}

export const saleText = {
  pickerPlaceholder: "Busca un producto activo por nombre o código",
  scanNotFound: "No hay un producto activo con ese código de barras.",
  phoneScanNotAdded: (code: string) => `No se agregó el código ${code}`,
  scanWhileCharging: "Llegó mientras se cobraba. Escanéalo de nuevo en la siguiente venta.",
  scanWhileUnconfirmed: "Esta venta espera confirmación y sus productos no pueden cambiar.",
  emptyLines: "Agrega productos con el buscador o leyendo su código de barras.",
  invalidQuantity: `Cada cantidad debe ser un entero entre ${quantityMin} y ${quantityMax.toLocaleString("es-MX")}.`,
  overStock: (stock: number) => `Solo hay ${Math.max(stock, 0)} uds. registradas.`,
  refreshed: "Actualizamos precios y existencias. Revisa la venta y confírmala de nuevo.",
  offlineTooLong: "Este dispositivo lleva más de 12 horas sin contactar al servidor. Conéctalo para seguir vendiendo.",
  notSaved: "Este dispositivo no pudo guardar la venta.",
  unconfirmed: (reason: string) =>
    `${reason} El servidor no confirmó la venta y puede que ya la tenga. No la cobres de nuevo: reintenta con los mismos productos.`,
  definitive: "Las ventas son definitivas: no se cancelan ni se editan.",
};

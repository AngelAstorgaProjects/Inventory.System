import type { ApiError } from "../../shared/api/apiRequest.ts";
import type { ProductListItem } from "../../shared/types/product.types";
import type { RegisteredSale } from "../../shared/types/sale.types";
import type { User } from "../../shared/types/user.types";
import type { SaleLine } from "../sales/register/config.ts";
import { unreachable } from "./connection.ts";
import type { KnownShift, OfflineDb, PendingSale } from "./offlineDb.ts";

export type Sender = { id: number; isAdmin: boolean };

// The catalog with the stock left to sell: the server does not know the pending sales yet
export function availableProducts(products: ProductListItem[], pending: PendingSale[]): ProductListItem[] {
  const sold = new Map<number, number>();
  for (const { productId, quantity } of pending.flatMap((sale) => sale.items)) {
    sold.set(productId, (sold.get(productId) ?? 0) + quantity);
  }
  return products.map((product) => ({ ...product, stockQuantity: product.stockQuantity - (sold.get(product.id) ?? 0) }));
}

// stop: nothing can be sent now. rejected: the server will never accept this sale.
// failed: the problem is not the sale, so it is tried again and cannot be discarded.
export function failureOf(error: unknown): "stop" | "failed" | "rejected" {
  if (unreachable(error)) return "stop";
  const { status, code } = error as ApiError;
  if ([401, 408, 429].includes(status)) return "stop";
  return status === 400 || (status < 500 && code) ? "rejected" : "failed";
}

// Sends the pending sales the user may send, oldest first. Rejects with the error that stopped it.
export async function sendPending(
  db: Pick<OfflineDb, "getPending" | "setPendingError" | "confirmPending">,
  user: Sender,
  send: (sale: PendingSale) => Promise<unknown>,
) {
  const sales = (await db.getPending()).filter((sale) => user.isAdmin || sale.sellerUserId === user.id);
  for (const sale of sales) {
    try {
      await send(sale);
    } catch (error) {
      const failure = failureOf(error);
      if (failure === "stop") throw error;
      await db.setPendingError(sale.id, (error as Error).message, failure === "rejected");
      continue;
    }
    // If this fails the sale is sent again, and the server answers with the one it has
    await db.confirmPending(sale);
  }
}

// Charges with the server when it answers, and on this device when it does not.
// Any other error is an answer about the sale: it is not saved. Rejects when the sale could not be saved either.
export async function chargeSale({ offline, online, saveOffline }: {
  offline: boolean;
  online: () => Promise<RegisteredSale>;
  saveOffline: () => Promise<void>;
}): Promise<{ kind: "registered"; sale: RegisteredSale } | { kind: "pending" }> {
  if (!offline) {
    try {
      return { kind: "registered", sale: await online() };
    } catch (error) {
      if (!unreachable(error)) throw error;
    }
  }
  await saveOffline();
  return { kind: "pending" };
}

// The checks of the server that this device can do alone. available already has the pending sales taken out.
export function offlineSaleError(lines: SaleLine[], shift: KnownShift | null, available: ProductListItem[]): string | null {
  if (!shift) return "Sin conexión solo se puede vender en un turno que este dispositivo ya vio abierto.";
  for (const line of lines) {
    const product = available.find((item) => item.id === line.productId);
    if (!product) return `${line.productName} no está en el catálogo guardado en este dispositivo.`;
    if (product.stockQuantity < line.quantity)
      return `No hay existencias suficientes de ${line.productName}: quedan ${Math.max(product.stockQuantity, 0)} uds.`;
  }
  return null;
}

export function toPendingSale(
  id: string, lines: SaleLine[], amountReceived: number, shift: KnownShift, user: User, soldAt: Date,
): PendingSale {
  return {
    id,
    sellerUserId: user.id,
    sellerName: `${user.name} ${user.lastName}`,
    cashShiftId: shift.id,
    soldAt: soldAt.toISOString(),
    amountReceived,
    items: lines.map(({ productId, productName, quantity, unitPrice }) => ({ productId, productName, quantity, unitPrice })),
  };
}

// Only the sales this user can still send. One with an error, or of somebody else, may need another person to sign in here.
export const blocksLogout = (pending: PendingSale[], userId: number) =>
  pending.some((sale) => sale.sellerUserId === userId && !sale.error);

// Its cash is already in the drawer, so the closing would not match
export const blocksClosing = (pending: PendingSale[], shiftId: string) => pending.some((sale) => sale.cashShiftId === shiftId);

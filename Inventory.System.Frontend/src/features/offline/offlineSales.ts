import type { ApiError } from "../../shared/api/apiRequest.ts";
import type { ProductListItem } from "../../shared/types/product.types";
import { unreachable } from "./connection.ts";
import type { OfflineDb, PendingSale } from "./offlineDb.ts";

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

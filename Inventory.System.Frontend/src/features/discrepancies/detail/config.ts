import type { ResolveStockCountRequest, StockCountItem } from "../../../shared/types/stockCount.types";

// Product ids are the keys of actualStock; it is missing when the difference is resolved without an adjustment
export type ResolveFormValues = { adjust: boolean; actualStock?: Record<string, number>; reason: string };

export const isPending = (item: StockCountItem) => item.difference !== 0 && item.resolvedAt === null;

// The stock may have moved since the count, so the difference is applied to the current one:
// counted 7 of 10 and then sold 2 leaves 8 in the system and 5 on the shelf.
export const suggestedStock = (item: StockCountItem) => Math.max(0, item.currentStock + item.difference);

export function toResolveRequest(items: StockCountItem[], { adjust, actualStock, reason }: ResolveFormValues): ResolveStockCountRequest {
  return {
    // The form rules require every actualStock when adjusting
    lines: items.map(({ productId }) => ({ productId, actualStock: adjust ? actualStock![productId] : null })),
    reason,
  };
}

export function statusOf(item: StockCountItem) {
  if (item.difference === 0) return { label: "Cuadra", tone: "product-status active" };
  if (item.resolvedAt === null) return { label: "Pendiente", tone: "out-of-stock" };
  return { label: item.stockMovementId ? "Resuelta con ajuste" : "Resuelta sin ajuste", tone: "product-status active" };
}

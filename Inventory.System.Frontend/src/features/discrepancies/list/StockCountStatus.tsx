import type { StockCountListItem } from "../../../shared/types/stockCount.types";

export function StockCountStatus({ count }: { count: StockCountListItem }) {
  if (count.pendingCount > 0) {
    return (
      <span className="out-of-stock">
        {count.pendingCount} {count.pendingCount === 1 ? "pendiente" : "pendientes"}
      </span>
    );
  }
  return <span className="product-status active">{count.differencesCount ? "Resuelto" : "Todo cuadra"}</span>;
}

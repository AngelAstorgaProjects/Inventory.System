import { dateTime, money } from "../../../shared/format";
import type { SaleListItem } from "../../../shared/types/sale.types";
import { RowActionsMenu, type RowAction } from "../../../shared/ui/molecules/RowActionsMenu";
import { SaleMarks } from "../SaleMarks";
import { salesList } from "./config";

// Content of one sale card in the mobile list; AppCardList draws the card around it.
export function SaleCard({ sale, actions }: { sale: SaleListItem; actions: RowAction<SaleListItem>[] }) {
  return (
    <>
      <div className="product-card-top">
        <div>
          <strong>{sale.saleNumber}</strong>
          <span className="product-id">
            {dateTime(sale.createdAt)} · {sale.userFullName}
          </span>
          <SaleMarks sale={sale} />
        </div>
        <span className="price-tag">{money(sale.total)}</span>
      </div>
      <div className="product-card-bottom">
        <span>
          {sale.itemCount} {sale.itemCount === 1 ? "artículo" : "artículos"}
        </span>
        <RowActionsMenu row={sale} actions={actions} ariaLabel={salesList.rowActionsLabel(sale)} />
      </div>
    </>
  );
}

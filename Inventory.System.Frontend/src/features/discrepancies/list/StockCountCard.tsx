import { dateTime } from "../../../shared/format";
import type { StockCountListItem } from "../../../shared/types/stockCount.types";
import { RowActionsMenu, type RowAction } from "../../../shared/ui/molecules/RowActionsMenu";
import { stockCountsList } from "./config";
import { StockCountStatus } from "./StockCountStatus";

// Content of one count card in the mobile list; AppCardList draws the card around it.
export function StockCountCard({ count, actions }: { count: StockCountListItem; actions: RowAction<StockCountListItem>[] }) {
  return (
    <>
      <div className="product-card-top">
        <div>
          <strong>{dateTime(count.createdAt)}</strong>
          <span className="product-id">Contó {count.userFullName}</span>
        </div>
        <StockCountStatus count={count} />
      </div>
      <div className="product-card-bottom">
        <span>
          {count.productsCount} contados · {count.differencesCount} con diferencia
        </span>
        <RowActionsMenu row={count} actions={actions} ariaLabel={stockCountsList.rowActionsLabel(count)} />
      </div>
    </>
  );
}

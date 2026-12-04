import { dateTime } from "../../../shared/format";
import type { StockMovementListItem } from "../../../shared/types/inventory.types";
import { RowActionsMenu, type RowAction } from "../../../shared/ui/molecules/RowActionsMenu";
import { movementsList } from "./config";
import { MovementType } from "./MovementType";
import { MovementQuantity } from "./MovementQuantity";

// Content of one movement card in the mobile list; AppCardList draws the card around it.
export function MovementCard({
  movement,
  actions,
}: {
  movement: StockMovementListItem;
  actions: RowAction<StockMovementListItem>[];
}) {
  return (
    <>
      <div className="product-card-top">
        <div>
          <strong>{movement.productName}</strong>
          <span className="product-id">
            {dateTime(movement.createdAt)} · {movement.userFullName}
          </span>
        </div>
        <MovementQuantity quantity={movement.quantity} />
      </div>
      <div className="product-card-bottom">
        <MovementType type={movement.type} />
        <span>
          {movement.previousStock} → {movement.newStock}
        </span>
        <RowActionsMenu row={movement} actions={actions} ariaLabel={movementsList.rowActionsLabel(movement)} />
      </div>
    </>
  );
}

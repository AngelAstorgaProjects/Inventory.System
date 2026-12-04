import { dateTime, money } from "../../../shared/format";
import type { CashShift } from "../../../shared/types/cash.types";
import { RowActionsMenu, type RowAction } from "../../../shared/ui/molecules/RowActionsMenu";
import { ShiftOutcome } from "../shift/ShiftOutcome";
import { shiftsList } from "./config";

// Content of one shift card in the mobile list; AppCardList draws the card around it.
export function ShiftCard({ shift, actions }: { shift: CashShift; actions: RowAction<CashShift>[] }) {
  return (
    <>
      <div className="product-card-top">
        <div>
          <strong>{dateTime(shift.openedAt)}</strong>
          <span className="product-id">Abrió {shift.openedByFullName}</span>
        </div>
        <span className="price-tag">{money(shift.expectedCash)}</span>
      </div>
      <div className="product-card-bottom">
        <ShiftOutcome shift={shift} />
        <span>Vendido {money(shift.cashSalesTotal)}</span>
        <RowActionsMenu row={shift} actions={actions} ariaLabel={shiftsList.rowActionsLabel(shift)} />
      </div>
    </>
  );
}

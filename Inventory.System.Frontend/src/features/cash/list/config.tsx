import type { TableColumnsType } from "antd";
import { dateTime, money } from "../../../shared/format";
import { CashShiftOrderBy, type CashShift, type CashShiftFilters } from "../../../shared/types/cash.types";
import type { RowAction } from "../../../shared/ui/molecules/RowActionsMenu";
import { ShiftOutcome } from "../shift/ShiftOutcome";

export const shiftsList = {
  title: "Historial de turnos",
  totalText: (total: number) => `${total} ${total === 1 ? "turno" : "turnos"}`,
  scrollX: 1200,
  rowActionsLabel: (shift: CashShift) => `Opciones del turno del ${dateTime(shift.openedAt)}`,
};

export function shiftRowActions({
  onDetail,
  onCut,
}: {
  onDetail: (shift: CashShift) => void;
  onCut: (shift: CashShift) => void;
}): RowAction<CashShift>[] {
  return [
    { key: "detail", label: "Ver detalle", onClick: onDetail },
    { key: "cut", label: "Ver corte", onClick: onCut },
  ];
}

// Without orderBy the API lists the newest first
export const initialShiftFilters: CashShiftFilters = {
  page: 1,
  pageSize: 10,
  status: null,
};

const optionalMoney = (amount: number | null) => (amount === null ? "—" : money(amount));

export const shiftColumns: TableColumnsType<CashShift> = [
  { title: "Apertura", key: CashShiftOrderBy.OpenedAt, dataIndex: "openedAt", width: 180, sorter: true, render: dateTime },
  { title: "Abrió", dataIndex: "openedByFullName", width: 160 },
  {
    title: "Cierre",
    dataIndex: "closedAt",
    width: 180,
    render: (closedAt: string | null) => (closedAt ? dateTime(closedAt) : "—"),
  },
  { title: "Cerró", dataIndex: "closedByFullName", width: 160, render: (name: string | null) => name ?? "—" },
  { title: "Fondo", dataIndex: "openingBalance", align: "right", render: money },
  { title: "Vendido", dataIndex: "cashSalesTotal", align: "right", render: money },
  { title: "Esperado", dataIndex: "expectedCash", align: "right", render: money },
  { title: "Contado", dataIndex: "countedCash", align: "right", render: optionalMoney },
  { title: "Diferencia", dataIndex: "difference", align: "right", render: optionalMoney },
  { title: "Resultado", key: "result", width: 190, render: (_: unknown, shift: CashShift) => <ShiftOutcome shift={shift} /> },
];

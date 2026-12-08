import { dateTime, money } from "../../../shared/format";
import type { CashShift } from "../../../shared/types/cash.types";
import { AppDetailModal } from "../../../shared/ui/organisms/AppDetailModal";
import { getCashShift } from "../cashApi";
import { ShiftOutcome } from "../shift/ShiftOutcome";

const optionalMoney = (amount: number | null) => (amount === null ? "—" : money(amount));

const shiftDetailItems = (shift: CashShift) => [
  { key: "opened", label: "Apertura", children: dateTime(shift.openedAt) },
  { key: "openedBy", label: "Abrió", children: shift.openedByFullName },
  { key: "closed", label: "Cierre", children: shift.closedAt ? dateTime(shift.closedAt) : "—" },
  { key: "closedBy", label: "Cerró", children: shift.closedByFullName ?? "—" },
  { key: "opening", label: "Fondo inicial", children: money(shift.openingBalance) },
  { key: "sales", label: "Ventas", children: shift.salesCount },
  ...(shift.lateSalesCount
    ? [{ key: "late", label: "Ventas tardías", children: `${shift.lateSalesCount} · ${money(shift.lateSalesTotal)}` }]
    : []),
  { key: "total", label: "Total vendido en efectivo", children: money(shift.cashSalesTotal) },
  { key: "expected", label: "Efectivo esperado", children: money(shift.expectedCash) },
  { key: "counted", label: "Efectivo contado", children: optionalMoney(shift.countedCash) },
  { key: "difference", label: "Diferencia", children: optionalMoney(shift.difference) },
  { key: "result", label: "Resultado", children: <ShiftOutcome shift={shift} /> },
];

export function ShiftDetailModal({ shiftId, onClose }: { shiftId: string; onClose: () => void }) {
  return (
    <AppDetailModal<CashShift, string>
      title="Detalle del turno"
      id={shiftId}
      load={getCashShift}
      items={shiftDetailItems}
      onClose={onClose}
    />
  );
}

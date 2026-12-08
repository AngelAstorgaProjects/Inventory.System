import { useState } from "react";
import { Button } from "antd";
import { dateTime, money } from "../../../shared/format";
import type { SaleDetail } from "../../../shared/types/sale.types";
import { AppDetailModal } from "../../../shared/ui/organisms/AppDetailModal";
import { ShiftDetailModal } from "../../cash/detail/ShiftDetailModal";
import { MovementDetailModal } from "../../movements/detail/MovementDetailModal";
import { SaleMarks } from "../SaleMarks";
import { getSale } from "../salesApi";

export function SaleDetailModal({ saleId, onClose }: { saleId: string; onClose: () => void }) {
  const [movementId, setMovementId] = useState<string | null>(null);
  const [shiftId, setShiftId] = useState<string | null>(null);

  const items = (sale: SaleDetail) => [
    { key: "number", label: "Folio", children: <strong>{sale.saleNumber}</strong> },
    { key: "date", label: "Fecha", children: dateTime(sale.createdAt) },
    ...(sale.syncedAt
      ? [
          { key: "synced", label: "Sincronización", children: dateTime(sale.syncedAt) },
          { key: "marks", label: "Origen", children: <SaleMarks sale={sale} /> },
        ]
      : []),
    { key: "user", label: "Registró", children: sale.userFullName },
    {
      key: "shift",
      label: "Turno",
      children: (
        <Button type="link" onClick={() => setShiftId(sale.cashShiftId)}>
          Ver turno
        </Button>
      ),
    },
    { key: "payment", label: "Método de pago", children: "Efectivo" },
    {
      key: "items",
      label: "Productos",
      children: (
        <div className="full-width">
          {sale.items.map((item) => (
            <div className="receipt-line" key={item.productId}>
              <strong>{item.productName}</strong>
              <div>
                <span>
                  {item.quantity} × {money(item.price)}
                </span>
                <strong>{money(item.subtotal)}</strong>
              </div>
              {item.catalogPrice !== null && item.catalogPrice !== item.price && (
                <p className="out-of-stock small-copy">Catálogo: {money(item.catalogPrice)}</p>
              )}
              {item.stockMovementId && (
                <Button type="link" onClick={() => setMovementId(item.stockMovementId)}>
                  Movimiento: {item.previousStock} → {item.newStock} uds.
                </Button>
              )}
            </div>
          ))}
        </div>
      ),
    },
    { key: "total", label: "Total", children: <strong>{money(sale.total)}</strong> },
    { key: "received", label: "Recibido", children: money(sale.amountReceived) },
    { key: "change", label: "Cambio", children: money(sale.change) },
  ];

  return (
    <>
      <AppDetailModal<SaleDetail, string> title="Detalle de venta" id={saleId} load={getSale} items={items} onClose={onClose} />
      {movementId !== null && <MovementDetailModal movementId={movementId} onClose={() => setMovementId(null)} />}
      {shiftId !== null && <ShiftDetailModal shiftId={shiftId} onClose={() => setShiftId(null)} />}
    </>
  );
}

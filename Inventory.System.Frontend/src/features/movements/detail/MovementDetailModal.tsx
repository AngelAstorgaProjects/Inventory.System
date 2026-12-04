import { useState } from "react";
import { Button } from "antd";
import { MOVEMENT_TYPE_LABELS } from "../../../shared/constants/movement.labels";
import { dateTime } from "../../../shared/format";
import type { StockMovementDetail } from "../../../shared/types/inventory.types";
import { AppDetailModal } from "../../../shared/ui/organisms/AppDetailModal";
import { SaleDetailModal } from "../../sales/detail/SaleDetailModal";
import { getStockMovement } from "../inventoryApi";
import { MovementQuantity } from "../list/MovementQuantity";

const movementDetailItems = (movement: StockMovementDetail, onSale: (saleId: string) => void) => [
  { key: "product", label: "Producto", children: movement.productName },
  { key: "type", label: "Tipo", children: MOVEMENT_TYPE_LABELS[movement.type] },
  { key: "quantity", label: "Cantidad", children: <MovementQuantity quantity={movement.quantity} /> },
  { key: "previous", label: "Existencias anteriores", children: `${movement.previousStock} uds.` },
  { key: "new", label: "Existencias posteriores", children: `${movement.newStock} uds.` },
  { key: "reason", label: "Motivo", children: movement.reason ?? "Sin motivo" },
  { key: "user", label: "Registró", children: movement.userFullName },
  { key: "date", label: "Fecha", children: dateTime(movement.createdAt) },
  ...(movement.saleId
    ? [{
        key: "sale",
        label: "Venta",
        children: (
          <Button type="link" onClick={() => onSale(movement.saleId!)}>
            Ver venta
          </Button>
        ),
      }]
    : []),
];

export function MovementDetailModal({ movementId, onClose }: { movementId: string; onClose: () => void }) {
  const [saleId, setSaleId] = useState<string | null>(null);

  return (
    <>
      <AppDetailModal
        title="Detalle del movimiento"
        id={movementId}
        load={getStockMovement}
        items={(movement) => movementDetailItems(movement, setSaleId)}
        onClose={onClose}
      />
      {saleId !== null && <SaleDetailModal saleId={saleId} onClose={() => setSaleId(null)} />}
    </>
  );
}

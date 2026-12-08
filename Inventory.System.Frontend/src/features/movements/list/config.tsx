import type { TableColumnsType } from "antd";
import { dateTime } from "../../../shared/format";
import {
  StockMovementOrderBy,
  type StockMovementFilters,
  type StockMovementListItem,
  type StockMovementType,
} from "../../../shared/types/inventory.types";
import type { RowAction } from "../../../shared/ui/molecules/RowActionsMenu";
import { MovementQuantity } from "./MovementQuantity";
import { MovementType } from "./MovementType";

export const movementsList = {
  title: "Movimientos",
  searchPlaceholder: "Buscar por producto o código…",
  totalText: (total: number) => `${total} ${total === 1 ? "movimiento" : "movimientos"}`,
  scrollX: 1000,
  entryButton: "Registrar entrada",
  adjustmentButton: "Ajustar existencias",
  exportButton: "Exportar a Excel",
  exportNeedsPeriod: "Elige un periodo válido en Desde y Hasta para exportar.",
  exportFileName: (from?: string, to?: string) => `movimientos-${from}-a-${to}.xlsx`,
  rowActionsLabel: (movement: StockMovementListItem) => `Opciones del movimiento de ${movement.productName}`,
};

export function movementRowActions({
  onDetail,
  onStockCount,
}: {
  onDetail: (movement: StockMovementListItem) => void;
  onStockCount: (movement: StockMovementListItem) => void;
}): RowAction<StockMovementListItem>[] {
  return [
    { key: "detail", label: "Ver detalle", onClick: onDetail },
    { key: "stockCount", label: "Ver conteo", hidden: (movement) => !movement.stockCountId, onClick: onStockCount },
  ];
}

// Without orderBy the API lists the newest first
export const initialMovementFilters: StockMovementFilters = {
  page: 1,
  pageSize: 10,
  type: null,
};

export const movementColumns: TableColumnsType<StockMovementListItem> = [
  {
    title: "Fecha",
    key: StockMovementOrderBy.CreatedAt,
    dataIndex: "createdAt",
    width: 190,
    sorter: true,
    render: dateTime,
  },
  {
    title: "Producto",
    key: StockMovementOrderBy.ProductName,
    dataIndex: "productName",
    sorter: true,
    render: (name: string) => <strong>{name}</strong>,
  },
  {
    title: "Tipo",
    dataIndex: "type",
    width: 110,
    render: (type: StockMovementType) => <MovementType type={type} />,
  },
  {
    title: "Cantidad",
    dataIndex: "quantity",
    align: "center",
    width: 110,
    render: (quantity: number) => <MovementQuantity quantity={quantity} />,
  },
  {
    title: "Antes → después",
    key: "balance",
    align: "center",
    width: 160,
    render: (_: unknown, movement: StockMovementListItem) => `${movement.previousStock} → ${movement.newStock}`,
  },
  {
    title: "Registró",
    dataIndex: "userFullName",
    width: 180,
  },
];

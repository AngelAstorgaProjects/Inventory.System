import type { TableColumnsType } from "antd";
import { dateTime } from "../../../shared/format";
import type { StockCountFilters, StockCountListItem } from "../../../shared/types/stockCount.types";
import type { RowAction } from "../../../shared/ui/molecules/RowActionsMenu";
import { StockCountStatus } from "./StockCountStatus";

export const stockCountsList = {
  title: "Discrepancias",
  searchPlaceholder: "Buscar por producto contado o código…",
  totalText: (total: number) => `${total} ${total === 1 ? "conteo" : "conteos"}`,
  scrollX: 860,
  newButton: "Nuevo conteo",
  continueButton: "Continuar conteo",
  rowActionsLabel: (count: StockCountListItem) => `Opciones del conteo del ${dateTime(count.createdAt)}`,
};

export function stockCountRowActions({
  onDetail,
}: {
  onDetail: (count: StockCountListItem) => void;
}): RowAction<StockCountListItem>[] {
  return [{ key: "detail", label: "Ver detalle", onClick: onDetail }];
}

// The API always lists the newest first
export const initialStockCountFilters: StockCountFilters = {
  page: 1,
  pageSize: 10,
  hasPending: null,
};

export const stockCountColumns: TableColumnsType<StockCountListItem> = [
  { title: "Fecha", dataIndex: "createdAt", width: 190, render: (date: string) => <strong>{dateTime(date)}</strong> },
  { title: "Contó", dataIndex: "userFullName" },
  { title: "Productos", dataIndex: "productsCount", align: "center", width: 110 },
  { title: "Diferencias", dataIndex: "differencesCount", align: "center", width: 120 },
  { title: "Estado", key: "status", width: 160, render: (_: unknown, count) => <StockCountStatus count={count} /> },
];

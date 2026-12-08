import type { TableColumnsType } from "antd";
import { dateTime, money } from "../../../shared/format";
import { SaleOrderBy, type SaleFilters, type SaleListItem } from "../../../shared/types/sale.types";
import { SaleMarks } from "../SaleMarks";
import type { RowAction } from "../../../shared/ui/molecules/RowActionsMenu";

export const salesList = {
  title: "Historial de ventas",
  searchPlaceholder: "Buscar por folio…",
  totalText: (total: number) => `${total} ${total === 1 ? "venta" : "ventas"}`,
  scrollX: 850,
  rowActionsLabel: (sale: SaleListItem) => `Opciones de la venta ${sale.saleNumber}`,
};

export function saleRowActions({ onDetail }: { onDetail: (sale: SaleListItem) => void }): RowAction<SaleListItem>[] {
  return [{ key: "detail", label: "Ver detalle", onClick: onDetail }];
}

// Without orderBy the API lists the newest first
export const initialSaleFilters: SaleFilters = {
  page: 1,
  pageSize: 10,
  userId: null,
};

export const saleColumns: TableColumnsType<SaleListItem> = [
  {
    title: "Folio",
    dataIndex: "saleNumber",
    width: 180,
    render: (saleNumber: string, sale) => (
      <>
        <strong>{saleNumber}</strong>
        <SaleMarks sale={sale} />
      </>
    ),
  },
  { title: "Fecha", key: SaleOrderBy.CreatedAt, dataIndex: "createdAt", width: 180, sorter: true, render: dateTime },
  { title: "Registró", dataIndex: "userFullName" },
  { title: "Artículos", dataIndex: "itemCount", align: "center", width: 110 },
  { title: "Total", key: SaleOrderBy.Total, dataIndex: "total", align: "right", width: 140, sorter: true, render: money },
];

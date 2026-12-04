import type { TableColumnsType } from "antd";
import { money } from "../../../shared/format";
import { IsActiveStatusText } from "../../../shared/ui/atoms/StatusText";
import { StockText } from "../../../shared/ui/atoms/StockText";
import type { RowAction } from "../../../shared/ui/molecules/RowActionsMenu";
import {
  ProductOrderBy,
  type ProductFilters,
  type ProductListItem,
} from "../../../shared/types/product.types";

export const productsList = {
  title: "Productos",
  searchPlaceholder: "Buscar por nombre o código…",
  totalText: (total: number) =>
    `${total} ${total === 1 ? "producto" : "productos"}`,
  scrollX: 900,
  addButton: "Agregar producto",
  rowActionsLabel: (product: ProductListItem) => `Opciones de ${product.name}`,
  statusAction: (product: ProductListItem) =>
    product.isActive ? "Desactivar" : "Activar",
  statusChanged: (product: ProductListItem) =>
    product.isActive ? "Producto desactivado." : "Producto activado.",
  deactivateTitle: (product: ProductListItem) => `¿Desactivar ${product.name}?`,
  deactivateContent:
    "El producto dejará de estar disponible para nuevas ventas. Sus ventas y movimientos no cambian.",
};

type ProductRowHandlers = {
  isAdmin: boolean;
  onDetail: (product: ProductListItem) => void;
  onEdit: (product: ProductListItem) => void;
  onChangeStatus: (product: ProductListItem) => void;
  onEntry: (product: ProductListItem) => void;
  onAdjust: (product: ProductListItem) => void;
};

export function productRowActions({
  isAdmin,
  onDetail,
  onEdit,
  onChangeStatus,
  onEntry,
  onAdjust,
}: ProductRowHandlers): RowAction<ProductListItem>[] {
  const detail: RowAction<ProductListItem> = {
    key: "detail",
    label: "Ver detalle",
    onClick: onDetail,
  };
  if (!isAdmin) return [detail];

  return [
    detail,
    { 
      key: "edit", 
      label: "Editar", 
      onClick: onEdit 
    },
    // The API rejects stock changes of inactive products
    { key: "entry", label: "Registrar entrada", hidden: (product) => !product.isActive, onClick: onEntry },
    { key: "adjust", label: "Ajustar existencias", hidden: (product) => !product.isActive, onClick: onAdjust },
    {
      key: "status",
      label: productsList.statusAction,
      danger: (product) => product.isActive,
      onClick: onChangeStatus,
    },
  ];
}

export const initialProductFilters: ProductFilters = {
  page: 1,
  pageSize: 10,
  isActive: null,
};

export const productColumns: TableColumnsType<ProductListItem> = [
  {
    title: "Producto",
    key: ProductOrderBy.Name,
    dataIndex: "name",
    sorter: true,
    render: (name: string) => <strong>{name}</strong>,
  },
  {
    title: "Código de barras",
    dataIndex: "barcode",
    width: 180,
    render: (barcode: string) => <span className="product-id">{barcode}</span>,
  },
  {
    title: "Precio",
    key: ProductOrderBy.UnitPrice,
    dataIndex: "unitPrice",
    align: "right",
    width: 130,
    sorter: true,
    render: (unitPrice: number) => (
      <strong className="price">{money(unitPrice)}</strong>
    ),
  },
  {
    title: "Existencias",
    key: ProductOrderBy.StockQuantity,
    dataIndex: "stockQuantity",
    align: "center",
    width: 150,
    sorter: true,
    render: (stock: number) => <StockText stock={stock} />,
  },
  {
    title: "Estado",
    dataIndex: "isActive",
    align: "center",
    width: 110,
    render: (isActive: boolean) => <IsActiveStatusText active={isActive} />,
  },
];

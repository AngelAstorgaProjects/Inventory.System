import type { PaginationResult } from "../../types/pagination.types";
import { Empty, Table, type TableProps } from "antd";
import { RowActionsMenu, type RowAction } from "./RowActionsMenu";

export type AppTableProps<T extends object> = {
  data: PaginationResult<T>;
  columns: TableProps<T>["columns"];
  pagination?: TableProps<T>["pagination"];
  rowKey?: TableProps<T>["rowKey"];
  loading?: TableProps<T>["loading"];
  scroll?: TableProps<T>["scroll"];
  locale?: TableProps<T>["locale"];
  onChange?: TableProps<T>["onChange"];
  rowActions?: RowAction<T>[];
  rowActionsLabel?: (row: T) => string;
};

export function AppTable<T extends object>({
  data,
  columns,
  pagination,
  rowKey,
  loading,
  scroll,
  locale,
  onChange,
  rowActions,
  rowActionsLabel,
}: AppTableProps<T>) {
  const tableColumns = [...(columns ?? [])];
  if (rowActions?.length) {
    tableColumns.push({
      title: "ACCIONES",
      key: "app-table-actions",
      align: "center",
      width: 120,
      render: (_value: unknown, row: T) => (
        <RowActionsMenu row={row} actions={rowActions} ariaLabel={rowActionsLabel?.(row)} />
      ),
    });
  }

  return (
    <Table<T>
      dataSource={data.items}
      columns={tableColumns}
      pagination={pagination === false ? false : {
        current: data.page,
        pageSize: data.pageSize,
        total: data.total,
        hideOnSinglePage: true,
        ...pagination,
      }}
      rowKey={rowKey}
      loading={loading}
      scroll={scroll}
      locale={{ emptyText: <Empty description="No hay resultados" />, ...locale }}
      onChange={onChange}
    />
  );
}

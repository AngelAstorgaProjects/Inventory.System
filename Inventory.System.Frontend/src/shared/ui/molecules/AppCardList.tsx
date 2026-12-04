import type { Key, ReactNode } from "react";
import { Card, Empty, Pagination, Spin, type TableProps } from "antd";
import type { PaginationResult } from "../../types/pagination.types";

export type AppCardListProps<T extends object> = {
  data: PaginationResult<T>;
  renderCard: (row: T) => ReactNode;
  onPageChange: (page: number) => void;
  totalText?: (total: number) => string;
  loading?: boolean;
  rowKey?: TableProps<T>["rowKey"];
};

// Mobile counterpart of AppTable: one card per row and the same server pagination, without column sorting.
export function AppCardList<T extends object>({
  data,
  renderCard,
  onPageChange,
  totalText,
  loading = false,
  rowKey = "id" as keyof T & string,
}: AppCardListProps<T>) {
  const keyOf = (row: T, index: number) =>
    (typeof rowKey === "function" ? rowKey(row, index) : row[rowKey as keyof T]) as Key;

  return (
    <Spin spinning={loading}>
      <div className="card-list">
        {totalText && <div className="list-count">{totalText(data.total)}</div>}
        {data.items.length === 0 && <Empty description="No hay resultados" />}
        {data.items.map((row, index) => (
          <Card key={keyOf(row, index)} size="small" className="record-card">
            {renderCard(row)}
          </Card>
        ))}
        <Pagination
          align="center"
          current={data.page}
          pageSize={data.pageSize}
          total={data.total}
          showSizeChanger={false}
          hideOnSinglePage
          onChange={onPageChange}
        />
      </div>
    </Spin>
  );
}

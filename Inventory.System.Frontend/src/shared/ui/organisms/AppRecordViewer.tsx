import type { ReactNode } from "react";
import { Alert } from "antd";
import { AppCardList } from "../molecules/AppCardList";
import { AppTable, type AppTableProps } from "../molecules/AppTable";
import { AppTableHeader, type AppTableHeaderProps } from "../molecules/AppTableHeader";

type AppRecordViewerProps<T extends object> = {
  header: AppTableHeaderProps;
  table: AppTableProps<T>;
  // With cards, narrow screens show one card per row instead of the table.
  cards?: {
    render: (row: T) => ReactNode;
    onPageChange: (page: number) => void;
    totalText?: (total: number) => string;
  };
  error?: string | null;
  tableClassName?: string;
};

export function AppRecordViewer<T extends object>({
  header,
  table,
  cards,
  error,
  tableClassName = "table-container",
}: AppRecordViewerProps<T>) {
  return (
    <section>
      {error && <Alert className="storage-alert" type="error" showIcon title={error} />}
      <AppTableHeader {...header} />
      <div className={cards ? `${tableClassName} desktop-records` : tableClassName}>
        <AppTable {...table} />
      </div>
      {cards && (
        <div className="mobile-records">
          <AppCardList
            data={table.data}
            loading={!!table.loading}
            rowKey={table.rowKey}
            renderCard={cards.render}
            onPageChange={cards.onPageChange}
            totalText={cards.totalText}
          />
        </div>
      )}
    </section>
  );
}

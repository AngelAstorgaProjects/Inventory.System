import { AppTable, type AppTableProps } from "../molecules/AppTable";
import { AppTableHeader, type AppTableHeaderProps } from "../molecules/AppTableHeader";

type AppRecordViewerProps<T extends object> = {
  header: AppTableHeaderProps;
  table: AppTableProps<T>;
  tableClassName?: string;
};

export function AppRecordViewer<T extends object>({
  header,
  table,
  tableClassName = "table-container",
}: AppRecordViewerProps<T>) {
  return (
    <section>
      <AppTableHeader {...header} />
      <div className={tableClassName}>
        <AppTable {...table} />
      </div>
    </section>
  );
}

import { REPORT_FREQUENCY_LABELS } from "../../../shared/constants/report.labels";
import type { ReportSchedule } from "../../../shared/types/report.types";
import { IsActiveStatusText } from "../../../shared/ui/atoms/StatusText";
import { RowActionsMenu, type RowAction } from "../../../shared/ui/molecules/RowActionsMenu";
import { nextRunText } from "../nextRun";
import { reportSchedulesList } from "./config";

// Content of one schedule card in the mobile list; AppCardList draws the card around it.
export function ReportScheduleCard({ schedule, actions }: { schedule: ReportSchedule; actions: RowAction<ReportSchedule>[] }) {
  return (
    <>
      <div className="product-card-top">
        <div>
          <strong>{reportSchedulesList.reportName}</strong>
          <span className="product-id">Próxima ejecución: {nextRunText(schedule)}</span>
          {schedule.lastFailedAt && (
            <span className="product-id">Último fallo: {reportSchedulesList.lastFailure(schedule)}</span>
          )}
        </div>
        <span className="soft-label">{REPORT_FREQUENCY_LABELS[schedule.frequency]}</span>
      </div>
      <div className="product-card-bottom">
        <IsActiveStatusText active={schedule.isActive} />
        <RowActionsMenu row={schedule} actions={actions} ariaLabel={reportSchedulesList.rowActionsLabel(schedule)} />
      </div>
    </>
  );
}

import type { TableColumnsType } from "antd";
import { REPORT_FREQUENCY_LABELS } from "../../../shared/constants/report.labels";
import { dateTime } from "../../../shared/format";
import type { PaginationFilters } from "../../../shared/types/pagination.types";
import type { ReportFrequency, ReportSchedule } from "../../../shared/types/report.types";
import { IsActiveStatusText } from "../../../shared/ui/atoms/StatusText";
import type { RowAction } from "../../../shared/ui/molecules/RowActionsMenu";
import { nextRunText } from "../nextRun";

export const reportSchedulesList = {
  title: "Configuración de reportes",
  addButton: "Programar reporte",
  // The only report type for now
  reportName: "Movimientos",
  scrollX: 900,
  rowActionsLabel: (schedule: ReportSchedule) => `Opciones del reporte ${REPORT_FREQUENCY_LABELS[schedule.frequency].toLowerCase()}`,
  statusChanged: (schedule: ReportSchedule) => (schedule.isActive ? "Programación desactivada." : "Programación activada."),
  deactivateTitle: "¿Desactivar la programación?",
  deactivateContent: "El reporte dejará de enviarse. Al activarla de nuevo no se enviará lo ocurrido mientras estuvo desactivada.",
  lastFailure: ({ lastFailedAt, lastError }: ReportSchedule) =>
    lastFailedAt ? `${dateTime(lastFailedAt)}: ${lastError}` : "—",
};

type ReportScheduleRowHandlers = {
  onEdit: (schedule: ReportSchedule) => void;
  onChangeStatus: (schedule: ReportSchedule) => void;
};

export function reportScheduleRowActions({ onEdit, onChangeStatus }: ReportScheduleRowHandlers): RowAction<ReportSchedule>[] {
  return [
    { key: "edit", label: "Editar", onClick: onEdit },
    {
      key: "status",
      label: (schedule) => (schedule.isActive ? "Desactivar" : "Activar"),
      danger: (schedule) => schedule.isActive,
      onClick: onChangeStatus,
    },
  ];
}

export const initialReportScheduleFilters: PaginationFilters = { page: 1, pageSize: 10 };

export const reportScheduleColumns: TableColumnsType<ReportSchedule> = [
  { title: "Reporte", key: "report", render: () => <strong>{reportSchedulesList.reportName}</strong> },
  {
    title: "Frecuencia",
    dataIndex: "frequency",
    render: (frequency: ReportFrequency) => <span className="soft-label">{REPORT_FREQUENCY_LABELS[frequency]}</span>,
  },
  { title: "Próxima ejecución", key: "nextRun", render: (_: unknown, schedule: ReportSchedule) => nextRunText(schedule) },
  {
    title: "Estado",
    dataIndex: "isActive",
    align: "center",
    width: 110,
    render: (isActive: boolean) => <IsActiveStatusText active={isActive} />,
  },
  { title: "Último fallo", key: "lastFailure", render: (_: unknown, schedule: ReportSchedule) => reportSchedulesList.lastFailure(schedule) },
];

import { useState } from "react";
import { App, Button } from "antd";
import { PlusOutlined } from "@ant-design/icons";
import { usePaginatedList } from "../../../shared/hooks/usePaginatedList";
import type { ReportSchedule } from "../../../shared/types/report.types";
import { AppRecordViewer } from "../../../shared/ui/organisms/AppRecordViewer";
import { useFeedback } from "../../../shared/useFeedback";
import { ReportScheduleFormModal } from "../form/ReportScheduleFormModal";
import { getReportSchedules, setReportScheduleStatus } from "../reportSchedulesApi";
import { initialReportScheduleFilters, reportScheduleColumns, reportScheduleRowActions, reportSchedulesList } from "./config";
import { ReportScheduleCard } from "./ReportScheduleCard";

type FormState = { schedule?: ReportSchedule } | null;

export function ReportSchedulesPage() {
  const feedback = useFeedback();
  const { modal } = App.useApp();
  const { data, loading, error, updateFilters, reload } = usePaginatedList(getReportSchedules, initialReportScheduleFilters);
  const [form, setForm] = useState<FormState>(null);

  function changeStatus(schedule: ReportSchedule) {
    const run = () =>
      feedback(() => setReportScheduleStatus(schedule.id, !schedule.isActive).then(reload), reportSchedulesList.statusChanged(schedule));

    if (!schedule.isActive) {
      void run();
      return;
    }
    modal.confirm({
      title: reportSchedulesList.deactivateTitle,
      content: reportSchedulesList.deactivateContent,
      okText: "Desactivar",
      okButtonProps: { danger: true },
      onOk: run,
    });
  }

  function saved() {
    reload();
    setForm(null);
  }

  const rowActions = reportScheduleRowActions({
    onEdit: (schedule) => setForm({ schedule }),
    onChangeStatus: changeStatus,
  });

  return (
    <>
      <AppRecordViewer
        error={error?.message}
        header={{
          title: reportSchedulesList.title,
          actions: (
            <Button type="primary" icon={<PlusOutlined />} onClick={() => setForm({})}>
              {reportSchedulesList.addButton}
            </Button>
          ),
        }}
        table={{
          data,
          columns: reportScheduleColumns,
          rowKey: "id",
          loading,
          rowActions,
          rowActionsLabel: reportSchedulesList.rowActionsLabel,
          scroll: { x: reportSchedulesList.scrollX },
          pagination: false,
        }}
        cards={{
          render: (schedule) => <ReportScheduleCard schedule={schedule} actions={rowActions} />,
          onPageChange: (page) => updateFilters({ page }),
        }}
      />
      {form && <ReportScheduleFormModal schedule={form.schedule} onSaved={saved} onClose={() => setForm(null)} />}
    </>
  );
}

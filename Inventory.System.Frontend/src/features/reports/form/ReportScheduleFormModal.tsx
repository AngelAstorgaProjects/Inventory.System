import { App, Form, Select } from "antd";
import { REPORT_FREQUENCY_LABELS } from "../../../shared/constants/report.labels";
import type { ReportFrequency, ReportSchedule } from "../../../shared/types/report.types";
import { AppFormModal } from "../../../shared/ui/organisms/AppFormModal";
import { createReportSchedule, updateReportSchedule } from "../reportSchedulesApi";
import { frequencyAlreadyExistsCode, frequencyNotes, reportScheduleFormText } from "./config";

type ReportScheduleFormModalProps = {
  // Missing when creating
  schedule?: ReportSchedule;
  onSaved: () => void;
  onClose: () => void;
};

type FormValues = { frequency: ReportFrequency };

const frequencyOptions = Object.entries(REPORT_FREQUENCY_LABELS).map(([value, label]) => ({ value, label }));

export function ReportScheduleFormModal({ schedule, onSaved, onClose }: ReportScheduleFormModalProps) {
  const { message } = App.useApp();

  async function save({ frequency }: FormValues) {
    if (schedule) await updateReportSchedule(schedule.id, frequency);
    else await createReportSchedule(frequency);
    void message.success(schedule ? reportScheduleFormText.updated : reportScheduleFormText.created);
    onSaved();
  }

  return (
    <AppFormModal<FormValues>
      title={schedule ? reportScheduleFormText.editTitle : reportScheduleFormText.createTitle}
      submitText={schedule ? reportScheduleFormText.editButton : reportScheduleFormText.createButton}
      initialValues={{ frequency: schedule?.frequency ?? "Daily" }}
      fieldErrors={{ [frequencyAlreadyExistsCode]: "frequency" }}
      onSubmit={save}
      onClose={onClose}
    >
      <p>{reportScheduleFormText.recipientsNote}</p>
      <Form.Item noStyle dependencies={["frequency"]}>
        {({ getFieldValue }) => (
          <Form.Item
            name="frequency"
            label="Frecuencia"
            rules={[{ required: true, message: "Elige una frecuencia." }]}
            extra={frequencyNotes[getFieldValue("frequency") as ReportFrequency]}
          >
            <Select options={frequencyOptions} />
          </Form.Item>
        )}
      </Form.Item>
    </AppFormModal>
  );
}

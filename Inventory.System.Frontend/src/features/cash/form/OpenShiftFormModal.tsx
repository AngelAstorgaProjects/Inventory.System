import { App, Form, InputNumber } from "antd";
import { AppFormModal } from "../../../shared/ui/organisms/AppFormModal";
import { openCashShift } from "../cashApi";
import { cashFormRules, cashFormText, type OpenShiftFormValues } from "./config";

export function OpenShiftFormModal({ onSaved, onClose }: { onSaved: () => void; onClose: () => void }) {
  const { message } = App.useApp();

  async function save(values: OpenShiftFormValues) {
    await openCashShift(values);
    void message.success(cashFormText.opened);
    onSaved();
  }

  return (
    <AppFormModal<OpenShiftFormValues>
      title={cashFormText.openTitle}
      submitText={cashFormText.openButton}
      onSubmit={save}
      onClose={onClose}
    >
      <Form.Item name="openingBalance" label="Fondo inicial" rules={cashFormRules.openingBalance} extra={cashFormText.openNote}>
        <InputNumber<number> min={0} step={0.01} prefix="$" suffix="MXN" className="full-width" autoFocus />
      </Form.Item>
    </AppFormModal>
  );
}

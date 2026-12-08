import { App, Descriptions, Form, InputNumber } from "antd";
import { money } from "../../../shared/format";
import type { CashShift } from "../../../shared/types/cash.types";
import { AppFormModal } from "../../../shared/ui/organisms/AppFormModal";
import { offlineDb } from "../../offline/offlineDb";
import { blocksClosing } from "../../offline/offlineSales";
import { rememberShift } from "../../offline/offlineStore";
import { closeCashShift } from "../cashApi";
import { ClosingResultText } from "../shift/ClosingResultText";
import { cashFormRules, cashFormText, closingPreview, closingResultText, type CloseShiftFormValues } from "./config";

// Recomputed on every keystroke; the API computes it again on save
function ClosingPreview({ shift }: { shift: CashShift }) {
  const counted = Form.useWatch<number | undefined>("countedCash", Form.useFormInstance());
  if (typeof counted !== "number" || counted < 0) return null;
  const preview = closingPreview(shift.openingBalance, shift.cashSalesTotal, counted);
  return (
    <p aria-live="polite">
      Diferencia: <strong>{money(preview.difference)}</strong> · <ClosingResultText result={preview.result} difference={preview.difference} />
    </p>
  );
}

export function CloseShiftFormModal({ shift, onSaved, onClose }: { shift: CashShift; onSaved: () => void; onClose: () => void }) {
  const { message } = App.useApp();

  async function save(values: CloseShiftFormValues) {
    // Read now: another tab may have sold since the form opened
    if (blocksClosing(await offlineDb.getPending().catch(() => []), shift.id)) throw new Error(cashFormText.pendingSales);
    const closing = await closeCashShift(shift.id, values);
    // At once: without a connection nothing else would stop a sale in this shift
    await rememberShift(null);
    void message.success(cashFormText.closed(closingResultText(closing.result, closing.difference)));
    onSaved();
  }

  return (
    <AppFormModal<CloseShiftFormValues>
      title={cashFormText.closeTitle}
      submitText={cashFormText.closeButton}
      onSubmit={save}
      onClose={onClose}
    >
      <Descriptions
        column={1}
        size="small"
        items={[
          { key: "opening", label: "Fondo inicial", children: money(shift.openingBalance) },
          { key: "sales", label: "Total vendido en efectivo", children: money(shift.cashSalesTotal) },
          { key: "expected", label: "Efectivo esperado", children: <strong>{money(shift.expectedCash)}</strong> },
        ]}
      />
      <Form.Item name="countedCash" label="Efectivo contado" rules={cashFormRules.countedCash}>
        <InputNumber<number> min={0} step={0.01} prefix="$" suffix="MXN" className="full-width" autoFocus />
      </Form.Item>
      <ClosingPreview shift={shift} />
      <p className="muted form-note">{cashFormText.closeNote}</p>
    </AppFormModal>
  );
}

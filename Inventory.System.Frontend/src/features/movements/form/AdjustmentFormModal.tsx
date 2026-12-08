import { App, Form, Input, InputNumber } from "antd";
import type { ProductListItem } from "../../../shared/types/product.types";
import { AppFormModal } from "../../../shared/ui/organisms/AppFormModal";
import { adjustStock } from "../inventoryApi";
import {
  addAdjustmentLine,
  movementFormRules,
  movementFormText,
  reasonMaxLength,
  toAdjustmentRequest,
  type AdjustmentFormLine,
  type AdjustmentFormValues,
} from "./config";
import { ProductLines } from "./ProductLines";

type AdjustmentFormModalProps = {
  // Set when the adjustment starts from a row of the products list
  product?: ProductListItem;
  onSaved: () => void;
  onClose: () => void;
};

export function AdjustmentFormModal({ product, onSaved, onClose }: AdjustmentFormModalProps) {
  const { message } = App.useApp();

  async function save(values: AdjustmentFormValues) {
    await adjustStock(toAdjustmentRequest(values));
    void message.success(movementFormText.adjusted);
    onSaved();
  }

  return (
    <AppFormModal<AdjustmentFormValues>
      title={movementFormText.adjustmentTitle}
      submitText={movementFormText.adjustmentButton}
      initialValues={{ lines: product ? addAdjustmentLine([], product) : [] }}
      onSubmit={save}
      onClose={onClose}
    >
      <ProductLines<AdjustmentFormLine>
        addLine={addAdjustmentLine}
        note={(line) => movementFormText.recordedStock(line.recordedStock)}
      >
        {(name) => (
          <Form.Item
            name={[name, "actualStock"]}
            className="entry-line-quantity"
            rules={[
              ...movementFormRules.actualStock,
              ({ getFieldValue }) => ({
                validator: async (_, actualStock?: number) => {
                  if (actualStock === getFieldValue(["lines", name, "recordedStock"])) throw new Error(movementFormText.sameStock);
                },
              }),
            ]}
          >
            <InputNumber<number> min={0} precision={0} placeholder="Real" aria-label="Cantidad real" className="full-width" />
          </Form.Item>
        )}
      </ProductLines>
      <Form.Item name="reason" label="Motivo" rules={movementFormRules.adjustmentReason}>
        <Input.TextArea rows={2} maxLength={reasonMaxLength} placeholder="Ej. Merma, producto caducado o corrección de conteo" />
      </Form.Item>
      <p className="muted form-note">{movementFormText.movementNote}</p>
    </AppFormModal>
  );
}

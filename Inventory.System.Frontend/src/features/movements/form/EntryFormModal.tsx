import { App, Form, Input, InputNumber } from "antd";
import type { ProductListItem } from "../../../shared/types/product.types";
import { AppFormModal } from "../../../shared/ui/organisms/AppFormModal";
import { registerEntry } from "../inventoryApi";
import {
  addEntryLine,
  movementFormRules,
  movementFormText,
  quantityMax,
  quantityMin,
  reasonMaxLength,
  toEntryRequest,
  type EntryFormLine,
  type EntryFormValues,
} from "./config";
import { ProductLines } from "./ProductLines";

type EntryFormModalProps = {
  // Set when the entry starts from a row of the products list
  product?: ProductListItem;
  onSaved: () => void;
  onClose: () => void;
};

export function EntryFormModal({ product, onSaved, onClose }: EntryFormModalProps) {
  const { message } = App.useApp();

  async function save(values: EntryFormValues) {
    await registerEntry(toEntryRequest(values));
    void message.success(movementFormText.entryRegistered);
    onSaved();
  }

  return (
    <AppFormModal<EntryFormValues>
      title={movementFormText.entryTitle}
      submitText={movementFormText.entryButton}
      initialValues={{ lines: product ? addEntryLine([], product) : [] }}
      onSubmit={save}
      onClose={onClose}
    >
      <ProductLines<EntryFormLine> addLine={addEntryLine}>
        {(name) => (
          <Form.Item name={[name, "quantity"]} rules={movementFormRules.quantity} className="entry-line-quantity">
            <InputNumber<number> min={quantityMin} max={quantityMax} precision={0} aria-label="Cantidad" className="full-width" />
          </Form.Item>
        )}
      </ProductLines>
      <Form.Item name="reason" label="Motivo" rules={movementFormRules.entryReason}>
        <Input.TextArea rows={2} maxLength={reasonMaxLength} placeholder="Ej. Compra al proveedor" />
      </Form.Item>
      <p className="muted form-note">{movementFormText.movementNote}</p>
    </AppFormModal>
  );
}

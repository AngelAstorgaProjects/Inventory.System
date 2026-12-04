import { useState } from "react";
import { App, Form, Input, InputNumber } from "antd";
import type { ProductListItem } from "../../../shared/types/product.types";
import { AppFormModal } from "../../../shared/ui/organisms/AppFormModal";
import { adjustStock } from "../inventoryApi";
import {
  adjustmentWithoutChangeCode,
  movementFormRules,
  movementFormText,
  productInactiveCode,
  reasonMaxLength,
  type AdjustmentFormValues,
} from "./config";
import { ProductPicker } from "./ProductPicker";

type AdjustmentFormModalProps = {
  // Set when the adjustment starts from a row of the products list
  product?: ProductListItem;
  onSaved: () => void;
  onClose: () => void;
};

export function AdjustmentFormModal({ product, onSaved, onClose }: AdjustmentFormModalProps) {
  const { message } = App.useApp();
  // The picked product, to show its recorded stock and check the actual one differs
  const [picked, setPicked] = useState(product);

  async function save(values: AdjustmentFormValues) {
    await adjustStock(values);
    void message.success(movementFormText.adjusted);
    onSaved();
  }

  return (
    <AppFormModal<AdjustmentFormValues>
      title={movementFormText.adjustmentTitle}
      submitText={movementFormText.adjustmentButton}
      initialValues={product && { productId: product.id }}
      fieldErrors={{ [productInactiveCode]: "productId", [adjustmentWithoutChangeCode]: "actualStock" }}
      onSubmit={save}
      onClose={onClose}
    >
      <Form.Item
        name="productId"
        label="Producto"
        rules={movementFormRules.productId}
        extra={picked && movementFormText.recordedStock(picked.stockQuantity)}
      >
        <ProductPicker initialProduct={product} onPick={setPicked} placeholder={movementFormText.pickerPlaceholder} />
      </Form.Item>
      <Form.Item
        name="actualStock"
        label="Cantidad real"
        dependencies={["productId"]}
        rules={[
          ...movementFormRules.actualStock,
          {
            validator: async (_, actualStock?: number) => {
              if (picked && actualStock === picked.stockQuantity) throw new Error(movementFormText.sameStock);
            },
          },
        ]}
      >
        <InputNumber<number> min={0} precision={0} suffix="uds." className="full-width" autoFocus={!!product} />
      </Form.Item>
      <Form.Item name="reason" label="Motivo" rules={movementFormRules.adjustmentReason}>
        <Input.TextArea rows={2} maxLength={reasonMaxLength} placeholder="Ej. Merma, producto caducado o corrección de conteo" />
      </Form.Item>
      <p className="muted form-note">{movementFormText.movementNote}</p>
    </AppFormModal>
  );
}

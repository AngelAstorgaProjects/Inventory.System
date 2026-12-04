import { App, Button, Form, Input, InputNumber } from "antd";
import { DeleteOutlined } from "@ant-design/icons";
import type { ProductListItem } from "../../../shared/types/product.types";
import { errorText } from "../../../shared/format";
import { BarcodeScanButton } from "../../../shared/ui/molecules/BarcodeScanButton";
import { AppFormModal } from "../../../shared/ui/organisms/AppFormModal";
import { getProducts } from "../../products/productsApi";
import { registerEntry } from "../inventoryApi";
import {
  addEntryLine,
  entryLinesRules,
  movementFormRules,
  movementFormText,
  quantityMax,
  quantityMin,
  reasonMaxLength,
  toEntryRequest,
  type EntryFormLine,
  type EntryFormValues,
} from "./config";
import { ProductPicker } from "./ProductPicker";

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
      <EntryLines />
      <Form.Item name="reason" label="Motivo" rules={movementFormRules.entryReason}>
        <Input.TextArea rows={2} maxLength={reasonMaxLength} placeholder="Ej. Compra al proveedor" />
      </Form.Item>
      <p className="muted form-note">{movementFormText.movementNote}</p>
    </AppFormModal>
  );
}

// Lives inside the form so the picker and the scanner can add lines to it.
function EntryLines() {
  const form = Form.useFormInstance<EntryFormValues>();
  const { message } = App.useApp();

  function add(product: Pick<ProductListItem, "id" | "name">) {
    const lines: EntryFormLine[] = form.getFieldValue("lines");
    form.setFieldValue("lines", addEntryLine(lines, product));
    void form.validateFields(["lines"]);
  }

  async function scan(code: string) {
    try {
      const page = await getProducts({ page: 1, pageSize: 10, search: code, isActive: true });
      const product = page.items.find((item) => item.barcode === code);
      if (product) add(product);
      else void message.error(movementFormText.scanNotFound);
    } catch (failure) {
      void message.error(errorText(failure));
    }
  }

  return (
    <>
      <Form.Item label="Agregar producto" required>
        <div className="entry-picker">
          {/* No value: after each pick the picker is ready for the next product */}
          <ProductPicker value={null} onPick={add} placeholder={movementFormText.pickerPlaceholder} autoFocus />
          <BarcodeScanButton label="Escanear" onScan={(code) => void scan(code)} />
        </div>
      </Form.Item>
      <Form.List name="lines" rules={entryLinesRules}>
        {(fields, { remove }, { errors }) => (
          <>
            {fields.length === 0 && <p className="muted">{movementFormText.emptyLines}</p>}
            {fields.map((field) => (
              <div key={field.key} className="entry-line">
                {/* onFinish only returns registered fields; without this the line is sent without its product */}
                <Form.Item name={[field.name, "productId"]} hidden noStyle>
                  <Input type="hidden" />
                </Form.Item>
                <span className="entry-line-name">{form.getFieldValue(["lines", field.name, "productName"])}</span>
                <Form.Item name={[field.name, "quantity"]} rules={movementFormRules.quantity} className="entry-line-quantity">
                  <InputNumber<number> min={quantityMin} max={quantityMax} precision={0} aria-label="Cantidad" className="full-width" />
                </Form.Item>
                <Button
                  type="text"
                  danger
                  icon={<DeleteOutlined />}
                  aria-label={`Quitar ${form.getFieldValue(["lines", field.name, "productName"])}`}
                  onClick={() => remove(field.name)}
                />
              </div>
            ))}
            <Form.ErrorList errors={errors} />
          </>
        )}
      </Form.List>
    </>
  );
}

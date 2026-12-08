import type { ReactNode } from "react";
import { App, Button, Form, Input } from "antd";
import { DeleteOutlined } from "@ant-design/icons";
import type { ProductListItem } from "../../../shared/types/product.types";
import { errorText } from "../../../shared/format";
import { BarcodeScanButton } from "../../../shared/ui/molecules/BarcodeScanButton";
import { getProducts } from "../../products/productsApi";
import { linesRules, movementFormText } from "./config";
import { ProductPicker } from "./ProductPicker";

type ProductLinesProps<Line> = {
  addLine: (lines: Line[], product: ProductListItem) => Line[];
  // Extra text under the product name
  note?: (line: Line) => string;
  // The quantity field of the line; name is its index in the list
  children: (name: number) => ReactNode;
};

// Lives inside the form so the picker and the scanner can add lines to it.
export function ProductLines<Line extends { productName: string }>({ addLine, note, children }: ProductLinesProps<Line>) {
  const form = Form.useFormInstance();
  const { message } = App.useApp();

  function add(product: ProductListItem) {
    form.setFieldValue("lines", addLine(form.getFieldValue("lines"), product));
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
      <Form.List name="lines" rules={linesRules}>
        {(fields, { remove }, { errors }) => (
          <>
            {fields.length === 0 && <p className="muted">{movementFormText.emptyLines}</p>}
            {fields.map((field) => {
              const line: Line = form.getFieldValue(["lines", field.name]);
              return (
                <div key={field.key} className="entry-line">
                  {/* onFinish only returns registered fields; without this the line is sent without its product */}
                  <Form.Item name={[field.name, "productId"]} hidden noStyle>
                    <Input type="hidden" />
                  </Form.Item>
                  <span className="entry-line-name">
                    {line.productName}
                    {note && <small className="muted entry-line-note">{note(line)}</small>}
                  </span>
                  {children(field.name)}
                  <Button
                    type="text"
                    danger
                    icon={<DeleteOutlined />}
                    aria-label={`Quitar ${line.productName}`}
                    onClick={() => remove(field.name)}
                  />
                </div>
              );
            })}
            <Form.ErrorList errors={errors} />
          </>
        )}
      </Form.List>
    </>
  );
}

import { App, Form, Input, InputNumber, Radio } from "antd";
import type { StockCountItem } from "../../../shared/types/stockCount.types";
import { AppFormModal } from "../../../shared/ui/organisms/AppFormModal";
import { reasonMaxLength } from "../../movements/form/config";
import { DifferenceText } from "../DifferenceText";
import { resolveStockCount } from "../stockCountsApi";
import { suggestedStock, toResolveRequest, type ResolveFormValues } from "./config";

type ResolveFormModalProps = {
  stockCountId: string;
  // Pending differences, all resolved the same way and with the same reason
  items: StockCountItem[];
  onSaved: () => void;
  onClose: () => void;
};

export function ResolveFormModal({ stockCountId, items, onSaved, onClose }: ResolveFormModalProps) {
  const { message } = App.useApp();

  async function save(values: ResolveFormValues) {
    await resolveStockCount(stockCountId, toResolveRequest(items, values));
    void message.success(items.length === 1 ? "Diferencia resuelta." : "Diferencias resueltas.");
    onSaved();
  }

  return (
    <AppFormModal<ResolveFormValues>
      title={items.length === 1 ? `Resolver diferencia de ${items[0].productName}` : `Resolver ${items.length} diferencias`}
      submitText="Resolver"
      initialValues={{
        adjust: true,
        actualStock: Object.fromEntries(items.map((item) => [String(item.productId), suggestedStock(item)])),
      }}
      onSubmit={save}
      onClose={onClose}
    >
      <Form.Item name="adjust" label="¿Cómo se resuelve?" required>
        <Radio.Group
          options={[
            { value: true, label: "Con ajuste: corregir las existencias" },
            { value: false, label: "Sin ajuste: las existencias están bien" },
          ]}
        />
      </Form.Item>
      <Form.Item noStyle shouldUpdate={(before: ResolveFormValues, after: ResolveFormValues) => before.adjust !== after.adjust}>
        {({ getFieldValue }) =>
          items.map((item) => (
            <div key={item.id} className="entry-line">
              <span className="entry-line-name">
                {item.productName} · <DifferenceText difference={item.difference} />
                <small className="muted entry-line-note">
                  Contado: {item.countedStock} · En sistema ahora: {item.currentStock}
                </small>
              </span>
              {getFieldValue("adjust") && (
                <Form.Item
                  name={["actualStock", String(item.productId)]}
                  label="Existencia final"
                  className="entry-line-quantity"
                  rules={[
                    { required: true, message: "Escribe la existencia final." },
                    { type: "integer", min: 0, message: "Debe ser un entero mayor o igual a cero." },
                    {
                      validator: async (_, actualStock?: number) => {
                        if (actualStock === item.currentStock) throw new Error("Es igual a la del sistema: no hay nada que ajustar.");
                      },
                    },
                  ]}
                >
                  <InputNumber<number>
                    min={0}
                    precision={0}
                    aria-label={`Existencia final de ${item.productName}`}
                    className="full-width"
                  />
                </Form.Item>
              )}
            </div>
          ))
        }
      </Form.Item>
      <Form.Item
        name="reason"
        label="Motivo"
        className="spaced-form"
        rules={[
          { required: true, whitespace: true, message: "Escribe el motivo." },
          { max: reasonMaxLength, message: `El motivo admite máximo ${reasonMaxLength} caracteres.` },
        ]}
      >
        <Input.TextArea rows={2} maxLength={reasonMaxLength} placeholder="Ej. Merma, entrada sin registrar o error al contar" />
      </Form.Item>
    </AppFormModal>
  );
}

import { App, Form, Input, InputNumber } from "antd";
import type {
  ProductListItem,
  SaveProductRequest,
} from "../../../shared/types/product.types";
import { BarcodeInput } from "../../../shared/ui/molecules/BarcodeInput";
import { AppFormModal } from "../../../shared/ui/organisms/AppFormModal";
import { createProduct, updateProduct } from "../productsApi";
import {
  barcodeAlreadyExistsCode,
  productFormRules,
  productFormText,
} from "./config";

type ProductFormModalProps = {
  // Missing when creating
  product?: ProductListItem;
  onSaved: () => void;
  onClose: () => void;
};

export function ProductFormModal({
  product,
  onSaved,
  onClose,
}: ProductFormModalProps) {
  const { message } = App.useApp();

  async function save(values: SaveProductRequest) {
    if (product) await updateProduct(product.id, values);
    else await createProduct(values);
    void message.success(
      product ? productFormText.updated : productFormText.created,
    );
    onSaved();
  }

  return (
    <AppFormModal<SaveProductRequest>
      title={product ? productFormText.editTitle : productFormText.createTitle}
      submitText={
        product ? productFormText.editButton : productFormText.createButton
      }
      initialValues={
        product && {
          name: product.name,
          unitPrice: product.unitPrice,
          barcode: product.barcode,
        }
      }
      fieldErrors={{ [barcodeAlreadyExistsCode]: "barcode" }}
      onSubmit={save}
      onClose={onClose}
    >
      <Form.Item
        name="name"
        label="Nombre del producto"
        rules={productFormRules.name}
      >
        <Input placeholder="Ej. Agua purificada 1 L" autoFocus />
      </Form.Item>
      <Form.Item
        name="barcode"
        label="Código de barras"
        rules={productFormRules.barcode}
      >
        <BarcodeInput placeholder="Ej. 7501000000001" />
      </Form.Item>
      <Form.Item
        name="unitPrice"
        label="Precio de venta"
        rules={productFormRules.unitPrice}
      >
        <InputNumber<number>
          prefix="$"
          suffix="MXN"
          min={0}
          precision={2}
          className="full-width"
        />
      </Form.Item>
      <p className="muted form-note">{productFormText.stockNote}</p>
    </AppFormModal>
  );
}

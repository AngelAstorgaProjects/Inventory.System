import type { Rule } from "antd/es/form";

// Same limits as the Product entity and the products table in the API.
const nameMaxLength = 100;
const barcodeMaxLength = 50;
const unitPriceMax = 99_999_999.99;

export const barcodeAlreadyExistsCode = "product.barcode_already_exists";

export const productFormRules: Record<"name" | "barcode" | "unitPrice", Rule[]> = {
  name: [
    { required: true, whitespace: true, message: "Escribe el nombre del producto." },
    { max: nameMaxLength, message: `El nombre admite máximo ${nameMaxLength} caracteres.` },
  ],
  barcode: [
    { required: true, whitespace: true, message: "Escribe el código de barras." },
    { max: barcodeMaxLength, message: `El código admite máximo ${barcodeMaxLength} caracteres.` },
  ],
  unitPrice: [
    { required: true, message: "Escribe el precio de venta." },
    { type: "number", min: 0, max: unitPriceMax, message: "El precio debe estar entre $0.00 y $99,999,999.99." },
  ],
};

export const productFormText = {
  createTitle: "Agregar producto",
  editTitle: "Editar producto",
  createButton: "Agregar producto",
  editButton: "Guardar cambios",
  created: "Producto agregado.",
  updated: "Producto actualizado.",
  stockNote: "Las existencias no se editan aquí: se cargan con las entradas de inventario.",
};

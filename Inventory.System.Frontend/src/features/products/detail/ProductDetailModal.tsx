import { dateTime, money } from "../../../shared/format";
import type { ProductDetail } from "../../../shared/types/product.types";
import { IsActiveStatusText } from "../../../shared/ui/atoms/StatusText";
import { StockText } from "../../../shared/ui/atoms/StockText";
import { AppDetailModal } from "../../../shared/ui/organisms/AppDetailModal";
import { getProduct } from "../productsApi";

const productDetailItems = (product: ProductDetail) => [
  { key: "name", label: "Nombre", children: product.name },
  { key: "barcode", label: "Código de barras", children: product.barcode },
  { key: "price", label: "Precio de venta", children: `${money(product.unitPrice)} MXN` },
  { key: "stock", label: "Existencias", children: <StockText stock={product.stockQuantity} /> },
  { key: "status", label: "Estado", children: <IsActiveStatusText active={product.isActive} /> },
  { key: "created", label: "Registrado", children: dateTime(product.createdAt) },
  { key: "updated", label: "Última modificación", children: dateTime(product.updatedAt) },
];

export function ProductDetailModal({ productId, onClose }: { productId: number; onClose: () => void }) {
  return (
    <AppDetailModal
      title="Detalle del producto"
      id={productId}
      load={getProduct}
      items={productDetailItems}
      onClose={onClose}
    />
  );
}

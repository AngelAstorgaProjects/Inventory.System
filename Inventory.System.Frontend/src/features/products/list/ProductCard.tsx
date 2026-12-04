import { money } from "../../../shared/format";
import type { ProductListItem } from "../../../shared/types/product.types";
import { IsActiveStatusText } from "../../../shared/ui/atoms/StatusText";
import { StockText } from "../../../shared/ui/atoms/StockText";
import { RowActionsMenu, type RowAction } from "../../../shared/ui/molecules/RowActionsMenu";
import { productsList } from "./config";

// Content of one product card in the mobile list; AppCardList draws the card around it.
export function ProductCard({ product, actions }: { product: ProductListItem; actions: RowAction<ProductListItem>[] }) {
  return (
    <>
      <div className="product-card-top">
        <div>
          <strong>{product.name}</strong>
          <span className="product-id">{product.barcode}</span>
        </div>
        <span className="price-tag">{money(product.unitPrice)}</span>
      </div>
      <div className="product-card-bottom">
        <StockText stock={product.stockQuantity} />
        <IsActiveStatusText active={product.isActive} />
        <RowActionsMenu row={product} actions={actions} ariaLabel={productsList.rowActionsLabel(product)} />
      </div>
    </>
  );
}

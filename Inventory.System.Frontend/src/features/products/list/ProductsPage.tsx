import { useState } from "react";
import { App, Button } from "antd";
import { PlusOutlined } from "@ant-design/icons";
import { useIsAdmin } from "../../auth/session/useSession";
import { usePaginatedList } from "../../../shared/hooks/usePaginatedList";
import type {
  ProductListItem,
  ProductOrderBy,
} from "../../../shared/types/product.types";
import { useFeedback } from "../../../shared/useFeedback";
import { IsActiveFilter } from "../../../shared/ui/molecules/IsActiveFilter";
import { AppRecordViewer } from "../../../shared/ui/organisms/AppRecordViewer";
import { tableChangeToFilters } from "../../../shared/utils/pagination";
import { ProductDetailModal } from "../detail/ProductDetailModal";
import { ProductFormModal } from "../form/ProductFormModal";
import { getProducts, setProductStatus } from "../productsApi";
import {
  initialProductFilters,
  productColumns,
  productRowActions,
  productsList,
} from "./config";
import { ProductCard } from "./ProductCard";
import { BarcodeScanButton } from "../../../shared/ui/molecules/BarcodeScanButton";
import { AdjustmentFormModal } from "../../movements/form/AdjustmentFormModal";
import { EntryFormModal } from "../../movements/form/EntryFormModal";

type FormState = { product?: ProductListItem } | null;
type StockFormState = { kind: "entry" | "adjustment"; product: ProductListItem } | null;

export function ProductsPage() {
  const isAdmin = useIsAdmin();
  const feedback = useFeedback();
  const { modal } = App.useApp();
  const { data, filters, loading, error, updateFilters, reload } =
    usePaginatedList(getProducts, initialProductFilters);
  const [form, setForm] = useState<FormState>(null);
  const [detailId, setDetailId] = useState<number | null>(null);
  const [scannedCode, setScannedCode] = useState<string>();
  const [stockForm, setStockForm] = useState<StockFormState>(null);

  function changeStatus(product: ProductListItem) {
    const run = () =>
      feedback(
        () => setProductStatus(product.id, !product.isActive).then(reload),
        productsList.statusChanged(product),
      );

    if (!product.isActive) {
      void run();
      return;
    }
    modal.confirm({
      title: productsList.deactivateTitle(product),
      content: productsList.deactivateContent,
      okText: "Desactivar",
      okButtonProps: { danger: true },
      onOk: run,
    });
  }

  function saved() {
    // A new product goes to the first page; an edited one stays where it is.
    if (form?.product) reload();
    else updateFilters({ page: 1 });
    setForm(null);
  }

  const rowActions = productRowActions({
    isAdmin,
    onDetail: (product) => setDetailId(product.id),
    onEdit: (product) => setForm({ product }),
    onChangeStatus: changeStatus,
    onEntry: (product) => setStockForm({ kind: "entry", product }),
    onAdjust: (product) => setStockForm({ kind: "adjustment", product }),
  });

  function stockSaved() {
    reload();
    setStockForm(null);
  }

  return (
    <>
      <AppRecordViewer
        error={error?.message}
        header={{
          title: productsList.title,
          actions: isAdmin && (
            <Button
              type="primary"
              icon={<PlusOutlined />}
              onClick={() => setForm({})}
            >
              {productsList.addButton}
            </Button>
          ),
          searchPlaceholder: productsList.searchPlaceholder,
          searchCallback: (search) => updateFilters({ search }),
          // Only a scan sets the search box from outside; typing stays inside it
          searchValue: scannedCode,
          searchActions: (
            <BarcodeScanButton
              onScan={(code) => {
                setScannedCode(code);
                updateFilters({ search: code });
              }}
            />
          ),
          filters: (
            <IsActiveFilter
              value={filters.isActive}
              onChange={(isActive) => updateFilters({ isActive })}
            />
          ),
          onClearFilters: () => updateFilters({ isActive: initialProductFilters.isActive }),
        }}
        table={{
          data,
          columns: productColumns,
          rowKey: "id",
          loading,
          rowActions,
          rowActionsLabel: productsList.rowActionsLabel,
          scroll: { x: productsList.scrollX },
          onChange: (pagination, _filters, sorter, extra) =>
            updateFilters(
              tableChangeToFilters<ProductOrderBy, ProductListItem>(
                pagination,
                sorter,
                extra,
              ),
            ),
          pagination: {
            showSizeChanger: false,
            showTotal: productsList.totalText,
          },
        }}
        cards={{
          render: (product) => (
            <ProductCard product={product} actions={rowActions} />
          ),
          onPageChange: (page) => updateFilters({ page }),
          totalText: productsList.totalText,
        }}
      />
      {form && (
        <ProductFormModal
          product={form.product}
          onSaved={saved}
          onClose={() => setForm(null)}
        />
      )}
      {stockForm?.kind === "entry" && (
        <EntryFormModal product={stockForm.product} onSaved={stockSaved} onClose={() => setStockForm(null)} />
      )}
      {stockForm?.kind === "adjustment" && (
        <AdjustmentFormModal product={stockForm.product} onSaved={stockSaved} onClose={() => setStockForm(null)} />
      )}
      {detailId !== null && (
        <ProductDetailModal
          productId={detailId}
          onClose={() => setDetailId(null)}
        />
      )}
    </>
  );
}

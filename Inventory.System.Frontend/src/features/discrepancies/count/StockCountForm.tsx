import { useCallback, useEffect, useState } from "react";
import { Link } from "react-router";
import { Alert, App, Button, Checkbox, InputNumber, Popconfirm, Spin, type TableColumnsType } from "antd";
import { errorText } from "../../../shared/format";
import type { ProductListItem } from "../../../shared/types/product.types";
import { BarcodeScanButton } from "../../../shared/ui/molecules/BarcodeScanButton";
import { AppRecordViewer } from "../../../shared/ui/organisms/AppRecordViewer";
import { useSession } from "../../auth/session/useSession";
import { getOpenCashShift } from "../../cash/cashApi";
import { useOffline } from "../../offline/offlineStore";
import { SyncButton } from "../../offline/PendingSales";
import { DifferenceText } from "../DifferenceText";
import { ProductMovementsDrawer } from "../ProductMovementsDrawer";
import { getActiveProducts, registerStockCount } from "../stockCountsApi";
import {
  countError,
  countSummary,
  countText,
  differenceOf,
  loadDraft,
  saveDraft,
  searchProducts,
  setCounted,
  toCountRequest,
  type CountDraft,
} from "./config";

type LoadState = "loading" | "ready" | "shift-open" | { error: string };

const pageSize = 20;

// Counts any of the active products. Nothing reaches the API until the count is finished; meanwhile the draft keeps it.
export function StockCountForm({ onSaved, onClose }: { onSaved: (id: string) => void; onClose: () => void }) {
  const { message, modal } = App.useApp();
  // RequireAuth only renders this with a user
  const userId = useSession().user!.id;
  const { pending } = useOffline();
  const [state, setState] = useState<LoadState>("loading");
  const [products, setProducts] = useState<ProductListItem[]>([]);
  const [draft, setDraft] = useState<CountDraft>(() => loadDraft(userId));
  const [draftSaved, setDraftSaved] = useState(true);
  const [search, setSearch] = useState("");
  const [scannedCode, setScannedCode] = useState<string>();
  // Fixed when the button is pressed, so a product does not disappear while its number is being typed
  const [uncountedIds, setUncountedIds] = useState<Set<number> | null>(null);
  const [page, setPage] = useState(1);
  const [error, setError] = useState<string | null>(null);
  const [movementsOf, setMovementsOf] = useState<ProductListItem | null>(null);

  const load = useCallback(
    () =>
      Promise.all([getOpenCashShift(), getActiveProducts()]).then(
        ([shift, active]) => {
          setProducts(active);
          setState(shift ? "shift-open" : "ready");
        },
        (failure) => setState({ error: errorText(failure) }),
      ),
    [],
  );

  useEffect(() => {
    void load();
  }, [load]);

  const { counted, differences } = countSummary(products, draft);

  function edit(next: CountDraft) {
    setDraft(next);
    setDraftSaved(saveDraft(userId, next));
    setError(null);
  }

  function searchFor(text: string) {
    setSearch(text);
    setPage(1);
  }

  function toggleUncounted() {
    const uncounted = products.filter((product) => draft[product.id] === undefined);
    setUncountedIds(uncountedIds ? null : new Set(uncounted.map((product) => product.id)));
    setPage(1);
  }

  async function save() {
    try {
      const { id } = await registerStockCount(toCountRequest(products, draft));
      saveDraft(userId, {});
      void message.success(countText.saved);
      onSaved(id);
    } catch (failure) {
      setError(errorText(failure));
      // A shift may have opened or a product been deactivated since the list loaded: show what there is now
      await load();
    }
  }

  function finish() {
    const invalid = countError(products, draft);
    if (invalid) {
      setError(invalid);
      return;
    }
    modal.confirm({
      title: "¿Terminar el conteo?",
      content: countText.confirm(counted, products.length, differences),
      okText: countText.finishButton,
      cancelText: "Seguir contando",
      onOk: save,
    });
  }

  const backButton = <Button onClick={onClose}>Volver</Button>;

  if (state === "loading") return <Spin className="full-width" />;
  if (typeof state === "object") return <Alert type="error" showIcon title={state.error} action={backButton} />;
  if (state === "shift-open") {
    return (
      <Alert
        type="warning"
        showIcon
        title="Cierra la caja para hacer el conteo"
        description={
          <>
            Con un turno abierto, las ventas cambian las existencias mientras cuentas. <Link to="/caja">Ir a Caja</Link>
          </>
        }
        action={backButton}
      />
    );
  }

  const countedInput = (product: ProductListItem) => (
    <InputNumber<number>
      aria-label={`Cantidad real de ${product.name}`}
      placeholder="Real"
      inputMode="numeric"
      value={draft[product.id] ?? null}
      status={countError([product], draft) ? "error" : undefined}
      onChange={(value) => edit(setCounted(draft, product.id, value))}
    />
  );
  const matchesCheck = (product: ProductListItem) => (
    <Checkbox
      aria-label={`${product.name} cuadra`}
      // Negative stock cannot be what was counted
      disabled={product.stockQuantity < 0}
      checked={differenceOf(draft, product) === 0}
      onChange={(event) => edit(setCounted(draft, product.id, event.target.checked ? product.stockQuantity : null))}
    >
      Cuadra
    </Checkbox>
  );
  // Only a product that does not match offers its movements
  const movementsLink = (product: ProductListItem) =>
    !!differenceOf(draft, product) && (
      <Button type="link" onClick={() => setMovementsOf(product)}>
        Ver movimientos
      </Button>
    );

  const columns: TableColumnsType<ProductListItem> = [
    {
      title: "Producto",
      dataIndex: "name",
      render: (name: string, product) => (
        <div className="product-cell">
          <strong>{name}</strong>
          <span className="product-id">{product.barcode}</span>
        </div>
      ),
    },
    { title: "En sistema", dataIndex: "stockQuantity", align: "center", width: 120 },
    { title: "Cantidad real", key: "counted", width: 150, render: (_: unknown, product) => countedInput(product) },
    { title: "¿Cuadra?", key: "matches", width: 120, render: (_: unknown, product) => matchesCheck(product) },
    {
      title: "Diferencia",
      key: "difference",
      align: "center",
      width: 130,
      render: (_: unknown, product) => <DifferenceText difference={differenceOf(draft, product)} />,
    },
    { title: "Movimientos", key: "movements", align: "center", width: 170, render: (_: unknown, product) => movementsLink(product) },
  ];

  const listed = searchProducts(uncountedIds ? products.filter((product) => uncountedIds.has(product.id)) : products, search);
  // A shorter list can leave the current page past the last one
  const currentPage = Math.min(page, Math.max(1, Math.ceil(listed.length / pageSize)));

  return (
    <>
      {pending.length > 0 && (
        <Alert
          className="storage-alert"
          type="warning"
          showIcon
          title="Sincroniza las ventas pendientes antes de contar."
          description="Sus piezas ya no están, pero el sistema aún no las descuenta."
          action={<SyncButton />}
        />
      )}
      {error && <Alert className="storage-alert" type="error" showIcon title={error} />}
      {!draftSaved && <Alert className="storage-alert" type="warning" showIcon title={countText.draftNotSaved} />}
      <AppRecordViewer<ProductListItem>
        header={{
          title: countText.title,
          actions: backButton,
          searchPlaceholder: countText.searchPlaceholder,
          searchCallback: searchFor,
          searchValue: scannedCode,
          searchActions: (
            <>
              <BarcodeScanButton
                onScan={(code) => {
                  setScannedCode(code);
                  searchFor(code);
                }}
              />
              <Button onClick={toggleUncounted}>{uncountedIds ? "Ver todos" : "Ver sin contar"}</Button>
            </>
          ),
        }}
        table={{
          data: {
            items: listed.slice((currentPage - 1) * pageSize, currentPage * pageSize),
            page: currentPage,
            pageSize,
            total: listed.length,
          },
          columns,
          rowKey: "id",
          scroll: { x: 910 },
          onChange: (pagination) => setPage(pagination.current ?? 1),
          pagination: { showSizeChanger: false, showTotal: countText.totalText },
        }}
        cards={{
          render: (product) => (
            <>
              <div className="product-card-top">
                <div>
                  <strong>{product.name}</strong>
                  <span className="product-id">{product.barcode}</span>
                </div>
                <span>En sistema: {product.stockQuantity}</span>
              </div>
              <div className="product-card-bottom">
                {countedInput(product)}
                {matchesCheck(product)}
              </div>
              <DifferenceText difference={differenceOf(draft, product)} />
              {movementsLink(product)}
            </>
          ),
          onPageChange: setPage,
          totalText: countText.totalText,
        }}
      />
      <div className="form-footer stock-count-footer">
        <strong aria-live="polite">{countText.progress(counted, products.length, differences)}</strong>
        <div className="stock-count-actions">
          <Popconfirm
            title="¿Descartar lo contado?"
            okText="Descartar"
            cancelText="Conservar"
            okButtonProps={{ danger: true }}
            onConfirm={() => edit({})}
          >
            <Button danger type="text" disabled={!counted}>
              Descartar
            </Button>
          </Popconfirm>
          <Button type="primary" disabled={!counted} onClick={finish}>
            {countText.finishButton}
          </Button>
        </div>
      </div>
      {movementsOf && (
        <ProductMovementsDrawer productId={movementsOf.id} productName={movementsOf.name} onClose={() => setMovementsOf(null)} />
      )}
    </>
  );
}

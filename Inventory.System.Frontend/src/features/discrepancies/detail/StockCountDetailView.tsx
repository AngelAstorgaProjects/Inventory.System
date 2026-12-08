import { useCallback, useEffect, useState } from "react";
import { Alert, Button, Spin, type TableColumnsType } from "antd";
import { dateTime, errorText } from "../../../shared/format";
import type { StockCountDetail, StockCountItem } from "../../../shared/types/stockCount.types";
import { RowActionsMenu, type RowAction } from "../../../shared/ui/molecules/RowActionsMenu";
import { AppRecordViewer } from "../../../shared/ui/organisms/AppRecordViewer";
import { MovementDetailModal } from "../../movements/detail/MovementDetailModal";
import { maxLines } from "../../movements/form/config";
import { countText } from "../count/config";
import { DifferenceText } from "../DifferenceText";
import { ProductMovementsDrawer } from "../ProductMovementsDrawer";
import { getStockCount } from "../stockCountsApi";
import { isPending, statusOf } from "./config";
import { ResolveFormModal } from "./ResolveFormModal";

const pageSize = 20;
const allMatch = "Todos los productos contados cuadran.";
const actionsLabel = (item: StockCountItem) => `Opciones de ${item.productName}`;

function ItemStatus({ item }: { item: StockCountItem }) {
  const { label, tone } = statusOf(item);
  return (
    <div>
      <span className={tone}>{label}</span>
      {item.resolvedAt && (
        <small className="muted entry-line-note">
          {item.resolutionReason} · {item.resolvedByFullName}, {dateTime(item.resolvedAt)}
        </small>
      )}
    </div>
  );
}

// The API resolves at most maxLines at a time; the rest stay pending for the next one
const resolvableOf = (items: StockCountItem[]) => items.filter(isPending).slice(0, maxLines);

const columns: TableColumnsType<StockCountItem> = [
  { title: "Producto", dataIndex: "productName", render: (name: string) => <strong>{name}</strong> },
  { title: "En sistema", dataIndex: "expectedStock", align: "center", width: 110 },
  { title: "Contado", dataIndex: "countedStock", align: "center", width: 100 },
  {
    title: "Diferencia",
    dataIndex: "difference",
    width: 120,
    render: (difference: number) => <DifferenceText difference={difference} />,
  },
  { title: "Estado", key: "status", width: 280, render: (_: unknown, item) => <ItemStatus item={item} /> },
];

type StockCountDetailViewProps = {
  stockCountId: string;
  // Right after a count is saved: opens the form to resolve its differences, if it has any
  resolveOnOpen: boolean;
  onClose: () => void;
};

export function StockCountDetailView({ stockCountId, resolveOnOpen, onClose }: StockCountDetailViewProps) {
  const [stockCount, setStockCount] = useState<StockCountDetail | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [showAll, setShowAll] = useState(false);
  const [page, setPage] = useState(1);
  const [resolving, setResolving] = useState<StockCountItem[] | null>(null);
  const [movementsOf, setMovementsOf] = useState<StockCountItem | null>(null);
  const [movementId, setMovementId] = useState<string | null>(null);

  const load = useCallback(
    () =>
      getStockCount(stockCountId).then(
        (loaded) => {
          setStockCount(loaded);
          setError(null);
          return loaded;
        },
        (failure) => {
          setError(errorText(failure));
          return null;
        },
      ),
    [stockCountId],
  );

  useEffect(() => {
    let current = true;
    void load().then((loaded) => {
      const items = resolvableOf(loaded?.items ?? []);
      if (current && resolveOnOpen && items.length) setResolving(items);
    });
    return () => {
      current = false;
    };
  }, [load, resolveOnOpen]);

  const backButton = <Button onClick={onClose}>Volver</Button>;

  if (!stockCount) {
    return error ? <Alert type="error" showIcon title={error} action={backButton} /> : <Spin className="full-width" />;
  }

  const differences = stockCount.items.filter((item) => item.difference !== 0);
  const pending = differences.filter(isPending);
  const resolvable = resolvableOf(stockCount.items);
  const listed = showAll ? stockCount.items : differences;

  const rowActions: RowAction<StockCountItem>[] = [
    { key: "movements", label: "Ver movimientos", onClick: setMovementsOf },
    { key: "resolve", label: "Resolver", hidden: (item) => !isPending(item), onClick: (item) => setResolving([item]) },
    {
      key: "adjustment",
      label: "Ver ajuste",
      hidden: (item) => item.stockMovementId === null,
      onClick: (item) => setMovementId(item.stockMovementId),
    },
  ];

  return (
    <>
      <AppRecordViewer<StockCountItem>
        error={error}
        header={{
          title: "Detalle del conteo",
          actions: (
            <>
              {backButton}
              {resolvable.length > 1 && (
                <Button type="primary" onClick={() => setResolving(resolvable)}>
                  Resolver pendientes ({resolvable.length})
                </Button>
              )}
              <Button
                onClick={() => {
                  setShowAll(!showAll);
                  setPage(1);
                }}
              >
                {showAll ? "Ver solo diferencias" : "Ver todos los productos"}
              </Button>
              <span>
                {dateTime(stockCount.createdAt)} · {stockCount.userFullName} · {countText.totalText(stockCount.items.length)},{" "}
                {differences.length} con diferencia, {pending.length} por resolver
              </span>
            </>
          ),
        }}
        table={{
          data: { items: listed.slice((page - 1) * pageSize, page * pageSize), page, pageSize, total: listed.length },
          columns,
          rowKey: "id",
          rowActions,
          rowActionsLabel: actionsLabel,
          scroll: { x: 900 },
          locale: { emptyText: allMatch },
          onChange: (pagination) => setPage(pagination.current ?? 1),
          pagination: { showSizeChanger: false, showTotal: countText.totalText },
        }}
        cards={{
          render: (item) => (
            <>
              <div className="product-card-top">
                <div>
                  <strong>{item.productName}</strong>
                  <span className="product-id">
                    En sistema {item.expectedStock} · Contado {item.countedStock}
                  </span>
                </div>
                <DifferenceText difference={item.difference} />
              </div>
              <div className="product-card-bottom">
                <ItemStatus item={item} />
                <RowActionsMenu row={item} actions={rowActions} ariaLabel={actionsLabel(item)} />
              </div>
            </>
          ),
          onPageChange: setPage,
          totalText: (total) => (total === 0 ? allMatch : countText.totalText(total)),
        }}
      />
      {resolving && (
        <ResolveFormModal
          stockCountId={stockCountId}
          items={resolving}
          onSaved={() => {
            setResolving(null);
            void load();
          }}
          onClose={() => setResolving(null)}
        />
      )}
      {movementsOf && (
        <ProductMovementsDrawer
          productId={movementsOf.productId}
          productName={movementsOf.productName}
          onClose={() => setMovementsOf(null)}
        />
      )}
      {movementId !== null && <MovementDetailModal movementId={movementId} onClose={() => setMovementId(null)} />}
    </>
  );
}

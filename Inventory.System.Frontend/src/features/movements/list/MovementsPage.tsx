import { useState } from "react";
import { Button } from "antd";
import { useNavigate } from "react-router";
import { PlusOutlined, SwapOutlined } from "@ant-design/icons";
import { usePaginatedList } from "../../../shared/hooks/usePaginatedList";
import type { StockMovementListItem, StockMovementOrderBy } from "../../../shared/types/inventory.types";
import { DateRangeFilter } from "../../../shared/ui/molecules/DateRangeFilter";
import { MovementTypeFilter } from "../../../shared/ui/molecules/MovementTypeFilter";
import { AppRecordViewer } from "../../../shared/ui/organisms/AppRecordViewer";
import { tableChangeToFilters } from "../../../shared/utils/pagination";
import { MovementDetailModal } from "../detail/MovementDetailModal";
import { AdjustmentFormModal } from "../form/AdjustmentFormModal";
import { EntryFormModal } from "../form/EntryFormModal";
import { getStockMovements } from "../inventoryApi";
import { initialMovementFilters, movementColumns, movementRowActions, movementsList } from "./config";
import { MovementCard } from "./MovementCard";

export function MovementsPage() {
  const navigate = useNavigate();
  const { data, filters, loading, error, updateFilters } = usePaginatedList(getStockMovements, initialMovementFilters);
  const [form, setForm] = useState<"entry" | "adjustment" | null>(null);
  const [detailId, setDetailId] = useState<string | null>(null);

  function saved() {
    // New movements are the newest, so they show on the first page
    updateFilters({ page: 1 });
    setForm(null);
  }

  const rowActions = movementRowActions({
    onDetail: (movement) => setDetailId(movement.id),
    onStockCount: (movement) => void navigate(`/discrepancias?conteo=${movement.stockCountId}`),
  });

  return (
    <>
      <AppRecordViewer
        error={error?.message}
        header={{
          title: movementsList.title,
          actions: (
            <>
              <Button type="primary" icon={<PlusOutlined />} onClick={() => setForm("entry")}>
                {movementsList.entryButton}
              </Button>
              <Button icon={<SwapOutlined />} onClick={() => setForm("adjustment")}>
                {movementsList.adjustmentButton}
              </Button>
            </>
          ),
          searchPlaceholder: movementsList.searchPlaceholder,
          searchCallback: (search) => updateFilters({ search }),
          filters: (
            <>
              <MovementTypeFilter value={filters.type} onChange={(type) => updateFilters({ type })} />
              <DateRangeFilter from={filters.from} to={filters.to} onChange={(range) => updateFilters(range)} />
            </>
          ),
          onClearFilters: () => updateFilters({ type: initialMovementFilters.type, from: undefined, to: undefined }),
        }}
        table={{
          data,
          columns: movementColumns,
          rowKey: "id",
          loading,
          rowActions,
          rowActionsLabel: movementsList.rowActionsLabel,
          scroll: { x: movementsList.scrollX },
          onChange: (pagination, _filters, sorter, extra) =>
            updateFilters(tableChangeToFilters<StockMovementOrderBy, StockMovementListItem>(pagination, sorter, extra)),
          pagination: {
            showSizeChanger: false,
            showTotal: movementsList.totalText,
          },
        }}
        cards={{
          render: (movement) => <MovementCard movement={movement} actions={rowActions} />,
          onPageChange: (page) => updateFilters({ page }),
          totalText: movementsList.totalText,
        }}
      />
      {form === "entry" && <EntryFormModal onSaved={saved} onClose={() => setForm(null)} />}
      {form === "adjustment" && <AdjustmentFormModal onSaved={saved} onClose={() => setForm(null)} />}
      {detailId !== null && <MovementDetailModal movementId={detailId} onClose={() => setDetailId(null)} />}
    </>
  );
}

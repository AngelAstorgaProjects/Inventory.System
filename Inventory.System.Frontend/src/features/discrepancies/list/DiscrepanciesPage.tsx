import { useState } from "react";
import { Button } from "antd";
import { PlusOutlined } from "@ant-design/icons";
import { useNavigate, useSearchParams } from "react-router";
import { usePaginatedList } from "../../../shared/hooks/usePaginatedList";
import { DateRangeFilter } from "../../../shared/ui/molecules/DateRangeFilter";
import { PendingFilter } from "../../../shared/ui/molecules/PendingFilter";
import { AppRecordViewer } from "../../../shared/ui/organisms/AppRecordViewer";
import { useSession } from "../../auth/session/useSession";
import { loadDraft } from "../count/config";
import { StockCountForm } from "../count/StockCountForm";
import { StockCountDetailView } from "../detail/StockCountDetailView";
import { getStockCounts } from "../stockCountsApi";
import { initialStockCountFilters, stockCountColumns, stockCountRowActions, stockCountsList } from "./config";
import { StockCountCard } from "./StockCountCard";

type View = { kind: "list" } | { kind: "count" } | { kind: "detail"; id: string; justSaved: boolean };

// ?conteo=<id> opens that count. The route mounts the page again on each navigation, so it is only read here.
export function DiscrepanciesPage() {
  const navigate = useNavigate();
  const linkedId = useSearchParams()[0].get("conteo");
  const [view, setView] = useState<View>(linkedId ? { kind: "detail", id: linkedId, justSaved: false } : { kind: "list" });
  // Replaces the URL so that reloading the list does not open the linked count again
  const showList = () => void navigate("/discrepancias", { replace: true });
  const showDetail = (id: string, justSaved: boolean) => setView({ kind: "detail", id, justSaved });

  if (view.kind === "count") return <StockCountForm onSaved={(id) => showDetail(id, true)} onClose={showList} />;
  if (view.kind === "detail") {
    return <StockCountDetailView stockCountId={view.id} resolveOnOpen={view.justSaved} onClose={showList} />;
  }
  return <StockCountsList onCount={() => setView({ kind: "count" })} onDetail={(id) => showDetail(id, false)} />;
}

// Mounted again each time the other views close, so it always shows the current counts
function StockCountsList({ onCount, onDetail }: { onCount: () => void; onDetail: (id: string) => void }) {
  // RequireAuth only renders this with a user
  const userId = useSession().user!.id;
  const [hasDraft] = useState(() => Object.keys(loadDraft(userId)).length > 0);
  const { data, filters, loading, error, updateFilters } = usePaginatedList(getStockCounts, initialStockCountFilters);

  const rowActions = stockCountRowActions({ onDetail: (count) => onDetail(count.id) });

  return (
    <AppRecordViewer
      error={error?.message}
      header={{
        title: stockCountsList.title,
        actions: (
          <Button type="primary" icon={<PlusOutlined />} onClick={onCount}>
            {hasDraft ? stockCountsList.continueButton : stockCountsList.newButton}
          </Button>
        ),
        searchPlaceholder: stockCountsList.searchPlaceholder,
        searchCallback: (search) => updateFilters({ search }),
        filters: (
          <>
            <PendingFilter value={filters.hasPending} onChange={(hasPending) => updateFilters({ hasPending })} />
            <DateRangeFilter from={filters.from} to={filters.to} onChange={(range) => updateFilters(range)} />
          </>
        ),
        onClearFilters: () =>
          updateFilters({ hasPending: initialStockCountFilters.hasPending, from: undefined, to: undefined }),
      }}
      table={{
        data,
        columns: stockCountColumns,
        rowKey: "id",
        loading,
        rowActions,
        rowActionsLabel: stockCountsList.rowActionsLabel,
        scroll: { x: stockCountsList.scrollX },
        onChange: (pagination) => updateFilters({ page: pagination.current }),
        pagination: { showSizeChanger: false, showTotal: stockCountsList.totalText },
      }}
      cards={{
        render: (count) => <StockCountCard count={count} actions={rowActions} />,
        onPageChange: (page) => updateFilters({ page }),
        totalText: stockCountsList.totalText,
      }}
    />
  );
}

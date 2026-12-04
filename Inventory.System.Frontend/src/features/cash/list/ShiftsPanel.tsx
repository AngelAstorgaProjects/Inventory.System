import { useState } from "react";
import { usePaginatedList } from "../../../shared/hooks/usePaginatedList";
import type { CashShift, CashShiftOrderBy } from "../../../shared/types/cash.types";
import { CashShiftStatusFilter } from "../../../shared/ui/molecules/CashShiftStatusFilter";
import { DateRangeFilter } from "../../../shared/ui/molecules/DateRangeFilter";
import { AppRecordViewer } from "../../../shared/ui/organisms/AppRecordViewer";
import { tableChangeToFilters } from "../../../shared/utils/pagination";
import { getCashShifts } from "../cashApi";
import { ShiftDetailModal } from "../detail/ShiftDetailModal";
import { initialShiftFilters, shiftColumns, shiftRowActions, shiftsList } from "./config";
import { ShiftCard } from "./ShiftCard";

export function ShiftsPanel({ onCut }: { onCut: (shift: CashShift) => void }) {
  const { data, filters, loading, error, updateFilters } = usePaginatedList(getCashShifts, initialShiftFilters);
  const [detailId, setDetailId] = useState<string | null>(null);

  const rowActions = shiftRowActions({ onDetail: (shift) => setDetailId(shift.id), onCut });

  return (
    <>
      <AppRecordViewer
        error={error?.message}
        header={{
          title: shiftsList.title,
          filters: (
            <>
              <CashShiftStatusFilter value={filters.status} onChange={(status) => updateFilters({ status })} />
              <DateRangeFilter from={filters.from} to={filters.to} onChange={(range) => updateFilters(range)} />
            </>
          ),
          onClearFilters: () => updateFilters({ status: initialShiftFilters.status, from: undefined, to: undefined }),
        }}
        table={{
          data,
          columns: shiftColumns,
          rowKey: "id",
          loading,
          rowActions,
          rowActionsLabel: shiftsList.rowActionsLabel,
          scroll: { x: shiftsList.scrollX },
          onChange: (pagination, _filters, sorter, extra) =>
            updateFilters(tableChangeToFilters<CashShiftOrderBy, CashShift>(pagination, sorter, extra)),
          pagination: { showSizeChanger: false, showTotal: shiftsList.totalText },
        }}
        cards={{
          render: (shift) => <ShiftCard shift={shift} actions={rowActions} />,
          onPageChange: (page) => updateFilters({ page }),
          totalText: shiftsList.totalText,
        }}
      />
      {detailId !== null && <ShiftDetailModal shiftId={detailId} onClose={() => setDetailId(null)} />}
    </>
  );
}

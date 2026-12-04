import { useState } from "react";
import { usePaginatedList } from "../../../shared/hooks/usePaginatedList";
import type { SaleListItem, SaleOrderBy } from "../../../shared/types/sale.types";
import { DateRangeFilter } from "../../../shared/ui/molecules/DateRangeFilter";
import { AppRecordViewer } from "../../../shared/ui/organisms/AppRecordViewer";
import { tableChangeToFilters } from "../../../shared/utils/pagination";
import { SaleDetailModal } from "../detail/SaleDetailModal";
import { getSales } from "../salesApi";
import { initialSaleFilters, saleColumns, saleRowActions, salesList } from "./config";
import { SaleCard } from "./SaleCard";
import { SellerFilter } from "./SellerFilter";

export function SalesPanel() {
  const { data, filters, loading, error, updateFilters } = usePaginatedList(getSales, initialSaleFilters);
  const [detailId, setDetailId] = useState<string | null>(null);

  const rowActions = saleRowActions({ onDetail: (sale) => setDetailId(sale.id) });

  return (
    <>
      <AppRecordViewer
        error={error?.message}
        header={{
          title: salesList.title,
          searchPlaceholder: salesList.searchPlaceholder,
          searchCallback: (search) => updateFilters({ search }),
          filters: (
            <>
              <SellerFilter value={filters.userId} onChange={(userId) => updateFilters({ userId })} />
              <DateRangeFilter from={filters.from} to={filters.to} onChange={(range) => updateFilters(range)} />
            </>
          ),
          onClearFilters: () => updateFilters({ userId: initialSaleFilters.userId, from: undefined, to: undefined }),
        }}
        table={{
          data,
          columns: saleColumns,
          rowKey: "id",
          loading,
          rowActions,
          rowActionsLabel: salesList.rowActionsLabel,
          scroll: { x: salesList.scrollX },
          onChange: (pagination, _filters, sorter, extra) =>
            updateFilters(tableChangeToFilters<SaleOrderBy, SaleListItem>(pagination, sorter, extra)),
          pagination: { showSizeChanger: false, showTotal: salesList.totalText },
        }}
        cards={{
          render: (sale) => <SaleCard sale={sale} actions={rowActions} />,
          onPageChange: (page) => updateFilters({ page }),
          totalText: salesList.totalText,
        }}
      />
      {detailId !== null && <SaleDetailModal saleId={detailId} onClose={() => setDetailId(null)} />}
    </>
  );
}

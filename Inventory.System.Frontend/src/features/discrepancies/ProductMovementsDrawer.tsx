import { useState } from "react";
import { Alert, Drawer } from "antd";
import { useNavigate } from "react-router";
import { usePaginatedList } from "../../shared/hooks/usePaginatedList";
import { StockMovementOrderBy, type StockMovementListItem } from "../../shared/types/inventory.types";
import { AppTable } from "../../shared/ui/molecules/AppTable";
import { tableChangeToFilters } from "../../shared/utils/pagination";
import { MovementDetailModal } from "../movements/detail/MovementDetailModal";
import { getStockMovements } from "../movements/inventoryApi";
import { initialMovementFilters, movementColumns, movementRowActions, movementsList } from "../movements/list/config";

const columns = movementColumns.filter((column) => column.key !== StockMovementOrderBy.ProductName);

// Movements of one product, over the screen that opened it so what was typed there is kept
export function ProductMovementsDrawer({
  productId,
  productName,
  onClose,
}: {
  productId: number;
  productName: string;
  onClose: () => void;
}) {
  const navigate = useNavigate();
  const { data, loading, error, updateFilters } = usePaginatedList(getStockMovements, { ...initialMovementFilters, productId });
  const [detailId, setDetailId] = useState<string | null>(null);

  return (
    <Drawer open size="min(860px, 100vw)" title={`Movimientos de ${productName}`} onClose={onClose}>
      {error && <Alert className="storage-alert" type="error" showIcon title={error.message} />}
      <AppTable<StockMovementListItem>
        data={data}
        columns={columns}
        rowKey="id"
        loading={loading}
        rowActions={movementRowActions({
          onDetail: (movement) => setDetailId(movement.id),
          onStockCount: (movement) => void navigate(`/discrepancias?conteo=${movement.stockCountId}`),
        })}
        rowActionsLabel={movementsList.rowActionsLabel}
        scroll={{ x: 760 }}
        onChange={(pagination, _filters, sorter, extra) =>
          updateFilters(tableChangeToFilters<StockMovementOrderBy, StockMovementListItem>(pagination, sorter, extra))
        }
        pagination={{ showSizeChanger: false, showTotal: movementsList.totalText }}
      />
      {detailId !== null && <MovementDetailModal movementId={detailId} onClose={() => setDetailId(null)} />}
    </Drawer>
  );
}

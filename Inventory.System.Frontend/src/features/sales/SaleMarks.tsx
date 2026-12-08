import { Flex, Tag } from "antd";
import type { SaleMarks as Marks } from "../../shared/types/sale.types";

// Nothing for a sale registered online
export function SaleMarks({ sale }: { sale: Marks }) {
  if (!sale.syncedAt) return null;
  return (
    <Flex gap={4} wrap>
      <Tag>Sin conexión</Tag>
      {sale.isLate && <Tag color="warning">Tardía</Tag>}
      {sale.hasPriceChange && <Tag color="warning">Precio distinto</Tag>}
      {sale.hasInactiveProduct && <Tag color="warning">Producto inactivo</Tag>}
      {sale.soldAtAdjusted && <Tag color="warning">Hora ajustada</Tag>}
    </Flex>
  );
}

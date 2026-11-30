import { Button, Empty } from "antd";

export function NoResults({ onClear }: { onClear?: () => void }) {
  return (
    <Empty
      image={Empty.PRESENTED_IMAGE_SIMPLE}
      description="No hay registros que mostrar"
    >
      {onClear && <Button onClick={onClear}>Limpiar filtros</Button>}
    </Empty>
  );
}
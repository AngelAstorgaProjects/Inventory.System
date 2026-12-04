import { Button, Dropdown } from "antd";

export type RowAction<T> = {
  key: string;
  label: string | ((row: T) => string);
  danger?: boolean | ((row: T) => boolean);
  // For actions that do not apply to some rows, e.g. deactivating your own user
  hidden?: (row: T) => boolean;
  onClick: (row: T) => void;
};

export function RowActionsMenu<T>({
  row,
  actions,
  ariaLabel = "Opciones de la fila",
}: {
  row: T;
  actions: RowAction<T>[];
  ariaLabel?: string;
}) {
  return (
    <Dropdown
      trigger={["click"]}
      menu={{
        items: actions.filter(({ hidden }) => !hidden?.(row)).map(({ key, label, danger, onClick }) => ({
          key,
          label: typeof label === "function" ? label(row) : label,
          danger: typeof danger === "function" ? danger(row) : danger,
          onClick: () => onClick(row),
        })),
      }}
    >
      <Button type="text" className="row-actions" aria-label={ariaLabel}>
        Opciones
      </Button>
    </Dropdown>
  );
}

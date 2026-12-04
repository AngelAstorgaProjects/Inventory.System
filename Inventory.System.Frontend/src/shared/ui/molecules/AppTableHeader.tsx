import { Button, Popover } from "antd";
import type { ReactNode } from "react";
import { PageHeading } from "../../ui";
import { SearchField } from "./SearchField";

export type AppTableHeaderProps = {
  title: string;
  searchCallback?: (value: string) => void;
  searchValue?: string;
  searchPlaceholder?: string;
  filters?: ReactNode;
  // Shows "Limpiar filtros" under the filters; search and order are kept
  onClearFilters?: () => void;
  actions?: ReactNode;
  searchActions?: ReactNode;
};

export function AppTableHeader({
  title,
  searchCallback,
  searchValue,
  searchPlaceholder,
  filters,
  onClearFilters,
  actions,
  searchActions,
}: AppTableHeaderProps) {
  return (
    <>
      <PageHeading title={title} />
      {(actions || searchCallback || searchActions || filters) && (
        <div className="module-toolbar">
          {actions}
          {searchCallback && (
            <SearchField
              callback={searchCallback}
              value={searchValue}
              placeholder={searchPlaceholder}
            />
          )}
          {searchActions}
          {filters && (
            <div className="toolbar-end">
              <Popover
                title="Filtros"
                trigger="click"
                content={
                  <>
                    {filters}
                    {onClearFilters && (
                      <div className="filters-clear">
                        <Button type="link" onClick={onClearFilters}>
                          Limpiar filtros
                        </Button>
                      </div>
                    )}
                  </>
                }
              >
                <Button>Filtros</Button>
              </Popover>
            </div>
          )}
        </div>
      )}
    </>
  );
}

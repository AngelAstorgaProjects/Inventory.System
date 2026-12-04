import { useEffect, useState } from "react";
import { Alert, Button, Descriptions, Empty, Table } from "antd";
import { dateTime, dayKey, errorText, money } from "../../../shared/format";
import type { CashCut, CashCutFilters, CashShift } from "../../../shared/types/cash.types";
import { DateRangeFilter } from "../../../shared/ui/molecules/DateRangeFilter";
import { getCashCut } from "../cashApi";

type Loaded = { key: string; cut?: CashCut; error?: string };

function cutFilters(shiftId?: string, from?: string, to?: string): CashCutFilters | null {
  if (shiftId) return { shiftId };
  return from && to ? { from, to } : null;
}

// Cut of the shift picked in the history, or of a period of sale days. Reading it changes nothing.
export function CashCutPanel({ shift, onPeriod }: { shift: CashShift | null; onPeriod: () => void }) {
  const today = dayKey();
  const [period, setPeriod] = useState<{ from?: string; to?: string }>({ from: today, to: today });
  const [loaded, setLoaded] = useState<Loaded>();
  const shiftId = shift?.id;
  const { from, to } = period;
  const filters = cutFilters(shiftId, from, to);
  const key = JSON.stringify(filters);

  useEffect(() => {
    const request = cutFilters(shiftId, from, to);
    if (!request) return;
    const requestKey = JSON.stringify(request);
    const controller = new AbortController();
    getCashCut(request, controller.signal).then(
      (cut) => !controller.signal.aborted && setLoaded({ key: requestKey, cut }),
      (failure) => !controller.signal.aborted && setLoaded({ key: requestKey, error: errorText(failure) }),
    );
    return () => controller.abort();
  }, [shiftId, from, to]);

  // Only the answer for the filters on screen; an older one is not shown while the new one loads
  const current = loaded?.key === key ? loaded : undefined;

  return (
    <section className="panel cash-panel" aria-labelledby="cash-cut-title">
      <div className="panel-heading">
        <h2 id="cash-cut-title">Corte de caja</h2>
        {shift && (
          <Button type="link" onClick={onPeriod}>
            Ver por periodo
          </Button>
        )}
      </div>
      {shift ? (
        <p className="muted">
          Turno abierto el {dateTime(shift.openedAt)} por {shift.openedByFullName}.
        </p>
      ) : (
        <div className="module-toolbar">
          <DateRangeFilter from={period.from} to={period.to} onChange={setPeriod} />
        </div>
      )}
      {!filters && <Alert type="info" showIcon title="Elige la fecha inicial y la final del periodo." />}
      {current?.error && <Alert type="error" showIcon title={current.error} />}
      {filters && !current?.error && (
        <>
          <Descriptions
            column={1}
            items={[{ key: "total", label: "Total vendido", children: <strong>{money(current?.cut?.total ?? 0)}</strong> }]}
          />
          <Table
            rowKey="productId"
            loading={!current}
            dataSource={current?.cut?.products ?? []}
            scroll={{ x: 460 }}
            pagination={{ pageSize: 10, hideOnSinglePage: true }}
            // Sales still come from the demo screen; until Sales uses the API there are none in the database
            locale={{
              emptyText: (
                <Empty
                  image={Empty.PRESENTED_IMAGE_SIMPLE}
                  description={shift ? "Este turno no tiene ventas registradas." : "No hay ventas registradas en este periodo."}
                />
              ),
            }}
            columns={[
              { title: "Producto", dataIndex: "productName" },
              { title: "Unidades vendidas", dataIndex: "quantity", align: "right" },
              { title: "Importe", dataIndex: "amount", align: "right", render: money },
            ]}
          />
        </>
      )}
    </section>
  );
}

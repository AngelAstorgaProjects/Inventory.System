import { useEffect, useState } from "react";
import type { ReactNode } from "react";
import { Alert, Spin } from "antd";
import { AppstoreOutlined, ShoppingCartOutlined, SwapOutlined, WalletOutlined } from "@ant-design/icons";
import { getOpenCashShift } from "../cash/cashApi";
import { useSession } from "../auth/session/useSession";
import { dateTime, errorText, money } from "../../shared/format";
import { Stats } from "../../shared/Stats";
import type { CashShift } from "../../shared/types/cash.types";
import type { DashboardSummary } from "../../shared/types/dashboard.types";
import { PageHeading } from "../../shared/ui/atoms/PageHeading";
import { getDashboardSummary } from "./dashboardApi";

type Loaded<T> = { data: T } | { error: string };

const count = (amount: number, one: string, many: string) => `${amount} ${amount === 1 ? one : many}`;

export function DashboardPage() {
  const user = useSession().user!;
  const [summary, setSummary] = useState<Loaded<DashboardSummary>>();
  const [shift, setShift] = useState<Loaded<CashShift | null>>();

  useEffect(() => {
    const controller = new AbortController();
    getDashboardSummary(controller.signal).then(
      (data) => !controller.signal.aborted && setSummary({ data }),
      (failure) => !controller.signal.aborted && setSummary({ error: errorText(failure) }),
    );
    getOpenCashShift().then(
      (data) => !controller.signal.aborted && setShift({ data }),
      (failure) => !controller.signal.aborted && setShift({ error: errorText(failure) }),
    );
    return () => controller.abort();
  }, []);

  const shiftCard = { label: "Turno de caja", icon: <WalletOutlined />, ...shiftStatus(shift) };

  return (
    <>
      <PageHeading
        title="Resumen de tu negocio"
        subtitle={`Hola, ${user.name.split(" ")[0]}. Así se mueve tu inventario.`}
      />
      {summary && "error" in summary && <Alert className="dashboard-error" type="error" showIcon title={summary.error} />}
      <Stats items={[...(summary && "error" in summary ? [] : summaryCards(summary?.data)), shiftCard]} />
      {summary && "data" in summary && (
        <div className="dashboard-grid">
          <WeeklySales days={summary.data.days} />
          <LowStock summary={summary.data} />
        </div>
      )}
    </>
  );
}

// Without data yet the cards show a spinner: a zero would look like a real figure
function summaryCards(summary?: DashboardSummary) {
  const today = summary?.days.at(-1);
  const yesterday = summary?.days.at(-2);
  const loading = <Spin size="small" />;
  return [
    {
      label: "Ventas de hoy",
      value: today ? money(today.amount) : loading,
      note: today && yesterday && `${count(today.salesCount, "venta", "ventas")}, ayer ${money(yesterday.amount)}`,
      icon: <ShoppingCartOutlined />,
    },
    {
      label: "Productos activos",
      value: summary?.products.activeCount ?? loading,
      note: summary && `${count(summary.products.totalCount, "producto", "productos")} en catálogo`,
      icon: <AppstoreOutlined />,
    },
    {
      label: "Existencias bajas",
      value: summary?.products.lowStockCount ?? loading,
      note: summary && `Productos con ${summary.lowStockMax} unidades o menos`,
      icon: <SwapOutlined />,
      tone: "amber",
    },
  ];
}

function shiftStatus(shift?: Loaded<CashShift | null>): { value: ReactNode; note?: string } {
  if (!shift) return { value: <Spin size="small" /> };
  if ("error" in shift) return { value: "Sin datos", note: shift.error };
  if (!shift.data) return { value: "Cerrado", note: "Abre un turno en Caja para vender" };
  return { value: "Abierto", note: `${shift.data.openedByFullName}, ${dateTime(shift.data.openedAt)}` };
}

function WeeklySales({ days }: { days: DashboardSummary["days"] }) {
  const max = Math.max(1, ...days.map((day) => day.amount));
  return (
    <section className="panel" aria-labelledby="weekly-sales-title">
      <div className="panel-heading">
        <div>
          <h2 id="weekly-sales-title">Ventas de la semana</h2>
          <p>Últimos 7 días · MXN</p>
        </div>
        <strong>{money(days.reduce((sum, day) => sum + day.amount, 0))}</strong>
      </div>
      <div className="weekly-chart">
        {days.map(({ day, amount }) => (
          <div className="chart-column" key={day}>
            <span>{money(amount)}</span>
            <div className="chart-track">
              <div className="chart-bar" style={{ height: `${(amount / max) * 100}%` }} title={`${day}: ${money(amount)}`} />
            </div>
            {/* With a time the day is read as local; alone it would be UTC and could show the day before */}
            <span>{new Date(`${day}T00:00`).toLocaleDateString("es-MX", { weekday: "short" })}</span>
          </div>
        ))}
      </div>
    </section>
  );
}

function LowStock({ summary: { products, lowStockProducts, lowStockMax } }: { summary: DashboardSummary }) {
  const hidden = products.lowStockCount - lowStockProducts.length;
  return (
    <section className="panel" aria-labelledby="low-stock-title">
      <div className="panel-heading">
        <h2 id="low-stock-title">Existencias bajas</h2>
      </div>
      {lowStockProducts.length === 0 && <p className="muted">Ningún producto activo tiene {lowStockMax} unidades o menos.</p>}
      <ul className="low-stock-list">
        {lowStockProducts.map((product) => (
          <li key={product.id}>
            <span>{product.name}</span>
            <strong className={product.stockQuantity <= 0 ? "negative" : undefined}>
              {product.stockQuantity < 0
                ? `Por revisar (${product.stockQuantity})`
                : product.stockQuantity === 0
                  ? "Agotado"
                  : count(product.stockQuantity, "unidad", "unidades")}
            </strong>
          </li>
        ))}
      </ul>
      {hidden > 0 && <p className="muted">Y {count(hidden, "producto", "productos")} más.</p>}
    </section>
  );
}

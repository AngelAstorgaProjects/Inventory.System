import { useCallback, useEffect, useState } from "react";
import { Link } from "react-router";
import { Alert, Button, Descriptions, Spin } from "antd";
import { useSession } from "../../auth/session/useSession";
import { dateTime, errorText, money } from "../../../shared/format";
import type { CashShift } from "../../../shared/types/cash.types";
import { UserRole } from "../../../shared/types/user.types";
import { blocksClosing } from "../../offline/offlineSales";
import { rememberShift, useOffline } from "../../offline/offlineStore";
import { SyncButton } from "../../offline/PendingSales";
import { getOpenCashShift } from "../cashApi";
import { CloseShiftFormModal } from "../form/CloseShiftFormModal";
import { OpenShiftFormModal } from "../form/OpenShiftFormModal";

type Loaded = { shift: CashShift | null } | { error: string };

// The open shift with its totals, or the button to open one when there is none (404 cash.no_open_shift)
export function OpenShiftPanel() {
  const user = useSession().user!;
  const [loaded, setLoaded] = useState<Loaded>();
  const [form, setForm] = useState<"open" | "close" | null>(null);

  const load = useCallback(() => {
    getOpenCashShift().then(
      (shift) => {
        setLoaded({ shift });
        void rememberShift(shift);
      },
      (failure) => setLoaded({ error: errorText(failure) }),
    );
  }, []);

  const { pending, offline } = useOffline();
  // Again after each sale is sent, because it changes the totals of the shift, and when the connection comes back
  useEffect(load, [load, pending.length, offline]);

  function saved() {
    setForm(null);
    load();
  }

  const shift = loaded && "shift" in loaded ? loaded.shift : null;
  // Only hides the button; the API answers 403 cash.not_shift_owner
  const pendingSales = !!shift && blocksClosing(pending, shift.id);
  const canClose = !!shift && (user.role === UserRole.Administrator || shift.openedByUserId === user.id);

  return (
    <section className="panel cash-panel" aria-labelledby="cash-shift-title">
      <div className="panel-heading">
        <h2 id="cash-shift-title">Turno de caja</h2>
        {loaded && "shift" in loaded && (
          <strong className={shift ? "positive" : "out-of-stock"}>{shift ? "Abierto" : "Sin turno abierto"}</strong>
        )}
      </div>
      {!loaded && <Spin className="full-width" />}
      {loaded && "error" in loaded && <Alert type="error" showIcon title={loaded.error} />}
      {loaded && "shift" in loaded && !shift && <p className="muted">Captura el fondo inicial para empezar a vender.</p>}
      {shift && (
        <Descriptions
          column={{ xs: 1, sm: 2 }}
          items={[
            { key: "opened", label: "Apertura", children: dateTime(shift.openedAt) },
            { key: "user", label: "Abrió", children: shift.openedByFullName },
            { key: "opening", label: "Fondo inicial", children: money(shift.openingBalance) },
            { key: "sales", label: "Ventas", children: shift.salesCount },
            { key: "total", label: "Total vendido en efectivo", children: money(shift.cashSalesTotal) },
            { key: "expected", label: "Efectivo esperado", children: <strong>{money(shift.expectedCash)}</strong> },
          ]}
        />
      )}
      {shift && !canClose && (
        <Alert type="info" showIcon title="Solo quien abrió el turno o un administrador puede cerrarlo." />
      )}
      {pendingSales && (
        <Alert
          type="warning"
          showIcon
          title="Este dispositivo tiene ventas de este turno sin sincronizar"
          description={<>Envíalas antes de cerrar, o el efectivo no cuadrará. <Link to="/ventas">Ver pendientes</Link></>}
          action={<SyncButton />}
        />
      )}
      <div className="form-footer modal-actions">
        {loaded && "shift" in loaded && !shift && (
          <Button type="primary" onClick={() => setForm("open")}>
            Abrir turno
          </Button>
        )}
        {canClose && (
          <Button type="primary" className="action-tone action-adjust" disabled={pendingSales} onClick={() => setForm("close")}>
            Cerrar turno
          </Button>
        )}
      </div>
      {form === "open" && <OpenShiftFormModal onSaved={saved} onClose={() => setForm(null)} />}
      {form === "close" && shift && <CloseShiftFormModal shift={shift} onSaved={saved} onClose={() => setForm(null)} />}
    </section>
  );
}

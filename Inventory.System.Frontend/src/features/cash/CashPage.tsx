import { useState } from "react";
import { Tabs } from "antd";
import { useIsAdmin } from "../auth/session/useSession";
import type { CashShift } from "../../shared/types/cash.types";
import { PageHeading } from "../../shared/ui/atoms/PageHeading";
import { CashCutPanel } from "./cut/CashCutPanel";
import { ShiftsPanel } from "./list/ShiftsPanel";
import { OpenShiftPanel } from "./shift/OpenShiftPanel";

export function CashPage() {
  // Only hides the history and the cut; the API answers 403 to a clerk
  const isAdmin = useIsAdmin();
  const [tab, setTab] = useState("current");
  const [cutShift, setCutShift] = useState<CashShift | null>(null);

  function showCut(shift: CashShift) {
    setCutShift(shift);
    setTab("cut");
  }

  return (
    <>
      <PageHeading title="Caja" subtitle="Abre un turno para registrar ventas y concilia el efectivo al cerrar." />
      {isAdmin ? (
        <Tabs
          activeKey={tab}
          onChange={setTab}
          // Each tab loads again when shown, so a shift opened or closed in another tab appears
          destroyOnHidden
          items={[
            { key: "current", label: "Turno actual", children: <OpenShiftPanel /> },
            { key: "history", label: "Historial de turnos", children: <ShiftsPanel onCut={showCut} /> },
            { key: "cut", label: "Corte de caja", children: <CashCutPanel shift={cutShift} onPeriod={() => setCutShift(null)} /> },
          ]}
        />
      ) : (
        <OpenShiftPanel />
      )}
    </>
  );
}

import { useState } from "react";
import { Tabs } from "antd";
import { useIsAdmin } from "../auth/session/useSession";
import { PageHeading } from "../../shared/ui/atoms/PageHeading";
import { PendingSales } from "../offline/PendingSales";
import { SalesPanel } from "./list/SalesPanel";
import { SaleRegister } from "./register/SaleRegister";

export function SalesPage() {
  // Only hides the history; the API answers 403 to a clerk
  const isAdmin = useIsAdmin();
  // A new sale reloads the history, while the sale being built stays in its tab
  const [salesVersion, setSalesVersion] = useState(0);
  const register = <SaleRegister onSaved={() => setSalesVersion((version) => version + 1)} />;

  return (
    <>
      <PageHeading title="Ventas" subtitle="Registra ventas en efectivo en el turno abierto." />
      <PendingSales />
      {isAdmin ? (
        <Tabs
          items={[
            { key: "new", label: "Nueva venta", children: register },
            { key: "history", label: "Historial de ventas", children: <SalesPanel key={salesVersion} /> },
          ]}
        />
      ) : (
        register
      )}
    </>
  );
}

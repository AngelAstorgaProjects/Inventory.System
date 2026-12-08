import { Alert, App, Button, Popconfirm } from "antd";
import { dateTime, errorText, money } from "../../shared/format";
import { useIsAdmin, useSession } from "../auth/session/useSession";
import { saleTotal } from "../sales/register/config";
import { offlineDb, type PendingSale } from "./offlineDb";
import { reloadOffline, sync, useOffline } from "./offlineStore";

const totalOf = (sale: PendingSale) => saleTotal(sale.items);

export function SyncButton() {
  const user = useSession().user!;
  const { syncing } = useOffline();
  return (
    <Button loading={syncing} onClick={() => void sync(user)}>
      Sincronizar ahora
    </Button>
  );
}

// The state of the connection and the sales this device still has to send. Nothing when all is in the server.
export function PendingSales() {
  const user = useSession().user!;
  const isAdmin = useIsAdmin();
  const { message } = App.useApp();
  const { offline, pending, catalogAt } = useOffline();
  if (!offline && !pending.length) return null;

  async function discard(sale: PendingSale) {
    try {
      await offlineDb.removePending(sale.id);
      await reloadOffline();
    } catch (failure) {
      void message.error(errorText(failure));
    }
  }

  const total = pending.reduce((cents, sale) => cents + Math.round(totalOf(sale) * 100), 0) / 100;
  const catalog = catalogAt ? `Existencias del ${dateTime(new Date(catalogAt).toISOString())}` : "Este dispositivo aún no tiene el catálogo";

  return (
    <Alert
      className="storage-alert"
      type="warning"
      showIcon
      title={offline ? "Sin conexión" : "Ventas por sincronizar"}
      action={<SyncButton />}
      description={
        <>
          {offline && <div>{catalog}</div>}
          {pending.length > 0 && (
            <>
              <strong>
                {pending.length} {pending.length === 1 ? "venta pendiente" : "ventas pendientes"} por {money(total)}
              </strong>
              <ul className="pending-sales">
                {pending.map((sale) => (
                  <li key={sale.id}>
                    <span>
                      {dateTime(sale.soldAt)} · {money(totalOf(sale))} · {sale.sellerName}
                    </span>
                    {sale.error && <span className="negative">{sale.error}</span>}
                    {!isAdmin && sale.sellerUserId !== user.id && (
                      <span>Debe iniciar sesión {sale.sellerName} o un administrador para enviarla.</span>
                    )}
                    {!isAdmin && sale.rejected && <span>Un administrador debe revisarla en este dispositivo.</span>}
                    {isAdmin && sale.rejected && (
                      <Popconfirm
                        title="El dinero de esta venta no quedará registrado. ¿Descartarla?"
                        okText="Descartar"
                        cancelText="Conservar"
                        okButtonProps={{ danger: true }}
                        onConfirm={() => discard(sale)}
                      >
                        <Button danger size="small">
                          Descartar
                        </Button>
                      </Popconfirm>
                    )}
                  </li>
                ))}
              </ul>
            </>
          )}
        </>
      }
    />
  );
}

import { useEffect, useEffectEvent, useState } from "react";
import { Link } from "react-router";
import { Alert, App, Button, ConfigProvider, InputNumber, Popconfirm, Spin, Tooltip } from "antd";
import { DeleteOutlined, ShoppingCartOutlined } from "@ant-design/icons";
import { ApiError } from "../../../shared/api/apiRequest";
import { errorText, money } from "../../../shared/format";
import type { ProductListItem } from "../../../shared/types/product.types";
import { BarcodeScanButton } from "../../../shared/ui/molecules/BarcodeScanButton";
import { useSession } from "../../auth/session/useSession";
import { ProductPicker } from "../../movements/form/ProductPicker";
import { canUseOffline, withTimeout } from "../../offline/connection";
import { offlineDb } from "../../offline/offlineDb";
import { chargeSale, offlineSaleError, toPendingSale } from "../../offline/offlineSales";
import { answerTimeoutMs, deviceProducts, findProducts, findShift, isOffline, reloadOffline, reportUnreachable, useOffline } from "../../offline/offlineStore";
import { getProduct } from "../../products/productsApi";
import { listenToScans } from "../scan/saleScans";
import { registerSale } from "../salesApi";
import {
  addSaleLine,
  amountMax,
  changeOf,
  exceedsStock,
  insufficientStockCode,
  lineSubtotal,
  quantityMax,
  quantityMin,
  refreshLines,
  removeSaleLine,
  saleError,
  saleText,
  saleTotal,
  setLineQuantity,
  toSaleRequest,
  unitCount,
  totalChangedCode,
  type SaleLine,
} from "./config";

type ShiftState = "loading" | "open" | "none" | { error: string };

// saleNumber is null while the sale is only in this device
type Charged = { saleNumber: string | null; total: number; amountReceived: number; change: number };

// Builds a cash sale in the open shift, with or without a connection. Any error keeps the lines, so the sale is not lost.
export function SaleRegister({ onSaved }: { onSaved: () => void }) {
  const { message, notification } = App.useApp();
  // RequireAuth only renders this with a user
  const user = useSession().user!;
  const [shift, setShift] = useState<ShiftState>("loading");
  // Kept while the sale is edited: if its answer was lost, sending it again must not charge twice
  const [saleId, setSaleId] = useState(() => crypto.randomUUID());
  // The server did not answer about this sale, so it may have it already: its products cannot change until it answers
  const [unanswered, setUnanswered] = useState(false);
  const [lines, setLines] = useState<SaleLine[]>([]);
  const [amountReceived, setAmountReceived] = useState<number | null>(null);
  const [saving, setSaving] = useState(false);
  // Scans still looking for their product: charging now would leave it out
  const [scans, setScans] = useState(0);
  const [error, setError] = useState<string | null>(null);
  const [saved, setSaved] = useState<Charged | null>(null);

  const { offline: disconnected } = useOffline();
  // Again when the connection changes, because this device may not know the shift. Never takes away a sale in progress.
  useEffect(() => {
    const show = (next: ShiftState) => setShift((current) => (current === "open" ? current : next));
    findShift().then(
      (open) => show(open ? "open" : "none"),
      (failure) => show({ error: errorText(failure) }),
    );
  }, [disconnected]);

  const total = saleTotal(lines);
  const change = amountReceived === null ? null : changeOf(total, amountReceived);

  // Always from the current lines: a slow scan must not bring old ones back
  function edit(change: (current: SaleLine[]) => SaleLine[]) {
    setLines(change);
    setError(null);
    setSaved(null);
  }

  async function scan(code: string, showError: (text: string) => void = (text) => void message.error(text)) {
    setScans((count) => count + 1);
    try {
      const product = (await findProducts(code)).find((item) => item.barcode === code);
      if (product) edit((current) => addSaleLine(current, product));
      else showError(saleText.scanNotFound);
    } catch (failure) {
      showError(errorText(failure));
    } finally {
      setScans((count) => count - 1);
    }
  }

  const scanFromPhone = useEffectEvent((code: string) => {
    // Stays until it is closed: the user is looking at the phone, which only knows that the barcode was sent
    const showError = (description: string) =>
      notification.error({ key: code, title: saleText.phoneScanNotAdded(code), description, duration: 0, placement: "bottomLeft" });
    if (saving) showError(saleText.scanWhileCharging);
    else if (unanswered) showError(saleText.scanWhileUnconfirmed);
    else void scan(code, showError);
  });
  const selling = shift === "open";
  useEffect(() => {
    if (!selling) return;
    const screen = new AbortController();
    void listenToScans((code) => scanFromPhone(code), screen.signal);
    return () => screen.abort();
  }, [selling]);

  function startSale() {
    setSaleId(crypto.randomUUID());
    setUnanswered(false);
    setLines([]);
    setAmountReceived(null);
  }

  // Checks with what the device has now, not with what the screen loaded
  async function saveOffline(amount: number) {
    reportUnreachable();
    const soldAt = new Date();
    let invalid: string | null;
    try {
      const [remembered, known, available] = await Promise.all([offlineDb.getUser(), offlineDb.getShift(), deviceProducts()]);
      // Also here: the app may have been open all that time
      invalid = canUseOffline(remembered, soldAt.getTime()) ? offlineSaleError(lines, known, available) : saleText.offlineTooLong;
      if (!invalid) await offlineDb.addPending(toPendingSale(saleId, lines, amount, known!, user, soldAt));
    } catch {
      invalid = saleText.notSaved;
    }
    if (invalid) throw new Error(invalid);
  }

  async function submit() {
    // Enter in the amount does not go through the button
    if (saving || scans) return;
    const invalid = saleError(lines, amountReceived);
    if (invalid || amountReceived === null) {
      setError(invalid);
      return;
    }

    setSaving(true);
    setError(null);
    let noAnswer = unanswered;
    try {
      // Only the server knows if it has an unanswered sale
      const offline = isOffline() && !unanswered;
      const result = await chargeSale({
        offline,
        online: () => withTimeout(registerSale(toSaleRequest(saleId, lines, amountReceived)), answerTimeoutMs),
        saveOffline: () => {
          if (!offline) noAnswer = true;
          return saveOffline(amountReceived);
        },
      });
      // The amount and the change are the ones of now: a repeated sale comes back with those of its first attempt
      setSaved({ saleNumber: result.kind === "registered" ? result.sale.saleNumber : null, total, amountReceived, change: change! });
      if (result.kind === "registered") {
        // Only a copy for when there is no connection: a failure here does not touch the sale
        offlineDb.subtractStock(lines).catch(() => undefined);
      } else {
        void reloadOffline();
      }
      startSale();
      onSaved();
    } catch (failure) {
      // These answers come after looking for the sale: the server does not have it
      if (failure instanceof ApiError && (failure.status === 404 || failure.status === 409)) noAnswer = false;
      setUnanswered(noAnswer);
      setError(noAnswer ? saleText.unconfirmed(errorText(failure)) : errorText(failure));
      // The price or the stock changed since the products were added: show the current ones before confirming again
      if (failure instanceof ApiError && (failure.code === totalChangedCode || failure.code === insufficientStockCode)) {
        await refresh();
      }
    } finally {
      setSaving(false);
    }
  }

  async function refresh() {
    try {
      const products: ProductListItem[] = await Promise.all(lines.map((line) => getProduct(line.productId)));
      setLines((current) => refreshLines(current, products));
      void message.info(saleText.refreshed);
    } catch (failure) {
      void message.error(errorText(failure));
    }
  }

  if (shift === "loading") return <Spin className="full-width" />;
  if (typeof shift === "object") return <Alert type="error" showIcon title={shift.error} />;
  if (shift === "none") {
    return (
      <Alert
        type="warning"
        showIcon
        title="Abre un turno de caja para vender"
        action={<Link to="/caja">Ir a Caja</Link>}
      />
    );
  }

  const locked = saving || unanswered;
  return (
    <div className="sales-layout">
      <section className="panel sales-catalog" aria-labelledby="sale-search-title">
        <div className="panel-heading">
          <h2 id="sale-search-title">Agregar productos</h2>
        </div>
        <div className="entry-picker">
          {/* No value: after each pick the picker is ready for the next product */}
          <ConfigProvider componentDisabled={locked}>
            <ProductPicker
              value={null}
              search={findProducts}
              onPick={(product) => edit((current) => addSaleLine(current, product))}
              placeholder={saleText.pickerPlaceholder}
              autoFocus
            />
            <BarcodeScanButton label="Escanear" onScan={(code) => void scan(code)} />
          </ConfigProvider>
        </div>
      </section>
      <aside className="cart-panel" aria-labelledby="sale-cart-title">
        <div className="panel-heading">
          <h2 id="sale-cart-title">
            <ShoppingCartOutlined /> Venta actual
          </h2>
          <span>{unitCount(lines)} artículos</span>
        </div>
        {saved && (
          <Alert
            className="sale-receipt"
            type="success"
            title={saved.saleNumber ? `Venta ${saved.saleNumber} registrada` : "Venta guardada en este dispositivo"}
            description={
              <>
                {!saved.saleNumber && <p className="small-copy">Pendiente de sincronizar</p>}
                <dl>
                  <div className="sale-receipt-change">
                    <dt>Cambio a entregar</dt>
                    <dd>{money(saved.change)}</dd>
                  </div>
                  <div>
                    <dt>Total</dt>
                    <dd>{money(saved.total)}</dd>
                  </div>
                  <div>
                    <dt>Recibido</dt>
                    <dd>{money(saved.amountReceived)}</dd>
                  </div>
                </dl>
              </>
            }
            closable={{ onClose: () => setSaved(null), "aria-label": "Cerrar aviso de venta" }}
          />
        )}
        {!lines.length && !saved && <p className="muted">{saleText.emptyLines}</p>}
        {lines.map((line) => (
          <div className="cart-line" key={line.productId}>
            <div className="cart-line-title">
              <strong>{line.productName}</strong>
              <Tooltip title="Quitar producto">
                <Button
                  danger
                  type="text"
                  icon={<DeleteOutlined />}
                  disabled={locked}
                  aria-label={`Quitar ${line.productName}`}
                  onClick={() => edit((current) => removeSaleLine(current, line.productId))}
                />
              </Tooltip>
            </div>
            <div className="cart-line-bottom">
              <InputNumber<number>
                aria-label={`Cantidad de ${line.productName}`}
                min={quantityMin}
                max={quantityMax}
                precision={0}
                value={line.quantity}
                disabled={locked}
                status={exceedsStock(line) ? "warning" : undefined}
                onChange={(quantity) => edit((current) => setLineQuantity(current, line.productId, quantity ?? quantityMin))}
              />
              <span>{money(line.unitPrice)} c/u</span>
              <strong>{money(lineSubtotal(line))}</strong>
            </div>
            {exceedsStock(line) && <p className="out-of-stock small-copy">{saleText.overStock(line.stockQuantity)}</p>}
          </div>
        ))}
        <div className="cart-total">
          <span>Total MXN</span>
          <strong>{money(total)}</strong>
        </div>
        <label htmlFor="sale-amount-received">Importe recibido</label>
        <InputNumber<number>
          id="sale-amount-received"
          className="full-width"
          min={0}
          max={amountMax}
          step={0.01}
          prefix="$"
          suffix="MXN"
          value={amountReceived}
          disabled={saving}
          onChange={(amount) => {
            setAmountReceived(amount);
            setError(null);
          }}
          onPressEnter={() => void submit()}
        />
        <p aria-live="polite">
          Cambio: <strong>{change === null ? "—" : money(change)}</strong>
        </p>
        {error && <Alert className="storage-alert" type="error" showIcon title={error} />}
        <Button block type="primary" className="action-tone action-save" loading={saving || scans > 0} disabled={!lines.length} onClick={() => void submit()}>
          Registrar venta
        </Button>
        {!!lines.length && (
          <Popconfirm
            title="¿Vaciar la venta actual?"
            okText="Vaciar venta"
            cancelText="Conservar"
            okButtonProps={{ danger: true, disabled: saving }}
            onConfirm={() => {
              edit(() => []);
              startSale();
            }}
          >
            <Button block danger type="text" disabled={saving}>
              Vaciar venta
            </Button>
          </Popconfirm>
        )}
        <p className="muted small-copy">{saleText.definitive}</p>
      </aside>
    </div>
  );
}

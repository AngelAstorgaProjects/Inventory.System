import { useRef, useState } from "react";
import { PageHeading } from "../../../shared/ui/atoms/PageHeading";
import { CameraReader } from "../../../shared/ui/molecules/BarcodeScanButton";
import { withTimeout } from "../../offline/connection";
import { answerTimeoutMs } from "../../offline/offlineStore";
import { publishScan } from "../salesApi";
import { createScanFilter, scanErrorText } from "./saleScans";

type SentScan = { id: number; code: string; status: string; failed?: boolean };

const shownScans = 10;

// Turns the phone into the barcode reader of the sale open on the computer. The sale is seen and charged there.
export function ScanForSalePage() {
  const [scans, setScans] = useState<SentScan[]>([]);
  const nextId = useRef(0);
  const [isNew] = useState(() => createScanFilter());

  async function send(code: string) {
    if (!isNew(code, Date.now())) return;
    const id = nextId.current++;
    const finish = (result: Pick<SentScan, "status" | "failed">) =>
      setScans((current) => current.map((scan) => (scan.id === id ? { ...scan, ...result } : scan)));
    setScans((current) => [{ id, code, status: "Enviando" }, ...current].slice(0, shownScans));
    try {
      // Never sent again by itself: if only the answer was lost, the product would be added twice
      await withTimeout(publishScan(code), answerTimeoutMs);
      finish({ status: "Enviado" });
    } catch (failure) {
      finish({ status: scanErrorText(failure), failed: true });
    }
  }

  return (
    <>
      <PageHeading
        title="Escanear para venta"
        subtitle="Abre Ventas en la computadora con tu mismo usuario. Para agregar otra pieza, retira el código y vuelve a mostrarlo."
      />
      <section className="panel scan-for-sale">
        <CameraReader continuous onScan={(code) => void send(code)} />
        <ul aria-live="polite" aria-label="Códigos escaneados">
          {scans.map((scan) => (
            <li key={scan.id}>
              <strong>{scan.code}</strong>
              <span className={scan.failed ? "out-of-stock" : "muted"}>{scan.status}</span>
            </li>
          ))}
        </ul>
      </section>
    </>
  );
}

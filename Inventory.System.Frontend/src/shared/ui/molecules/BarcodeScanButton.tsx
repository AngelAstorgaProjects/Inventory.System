import { useEffect, useRef, useState } from "react";
import { Alert, Button, Modal } from "antd";
import { BarcodeOutlined } from "@ant-design/icons";
import type { IScannerControls } from "@zxing/browser";
import type { DecodeHintType as HintType } from "@zxing/library";
import { cameraErrorText } from "../../utils/camera";

type BarcodeScanButtonProps = {
  onScan: (code: string) => void;
  label?: string;
  // Icon-only button, e.g. inside an input
  compact?: boolean;
};

// Opens the camera in a modal and returns the first barcode it reads. The camera turns off when the modal closes.
export function BarcodeScanButton({ onScan, label = "Escanear", compact = false }: BarcodeScanButtonProps) {
  const [open, setOpen] = useState(false);

  function scanned(code: string) {
    setOpen(false);
    onScan(code);
  }

  return (
    <>
      <Button
        icon={<BarcodeOutlined />}
        aria-label={compact ? label : undefined}
        type={compact ? "text" : "default"}
        size={compact ? "small" : undefined}
        onClick={() => setOpen(true)}
      >
        {!compact && label}
      </Button>
      <Modal centered open={open} title="Escanear código de barras" footer={null} onCancel={() => setOpen(false)} destroyOnHidden>
        {open && <CameraReader onScan={scanned} />}
      </Modal>
    </>
  );
}

// continuous keeps reading after the first barcode, and calls onScan for every read of the same one
export function CameraReader({ onScan, continuous = false }: { onScan: (code: string) => void; continuous?: boolean }) {
  const previewRef = useRef<HTMLDivElement>(null);
  const onScanRef = useRef(onScan);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    onScanRef.current = onScan;
  }, [onScan]);

  useEffect(() => {
    // Each run gets its own <video>: stopping a reader clears its video, and in StrictMode
    // the first, cancelled run can finish starting after the second one and blank a shared one.
    const video = document.createElement("video");
    video.muted = true;
    video.playsInline = true;
    video.setAttribute("aria-label", "Vista de la cámara");
    previewRef.current?.append(video);

    let controls: IScannerControls | undefined;
    let finished = false;
    const stop = () => {
      finished = true;
      controls?.stop();
      video.remove();
    };

    // Loaded on the first scan, so the reader does not weigh on every page load
    Promise.all([import("@zxing/browser"), import("@zxing/library")])
      .then(([{ BrowserMultiFormatReader }, { BarcodeFormat, DecodeHintType }]) => {
        // Only the formats printed on retail products: fewer candidates read faster and from worse images
        const hints = new Map<HintType, unknown>([
          [DecodeHintType.POSSIBLE_FORMATS, [
            BarcodeFormat.EAN_13, BarcodeFormat.EAN_8, BarcodeFormat.UPC_A, BarcodeFormat.UPC_E, BarcodeFormat.CODE_128,
          ]],
          [DecodeHintType.TRY_HARDER, true],
        ]);
        // Faster than the default 500 ms: a couple of blurred frames must not look like the barcode left the camera
        const options = continuous ? { delayBetweenScanAttempts: 200, delayBetweenScanSuccess: 200 } : undefined;
        return new BrowserMultiFormatReader(hints, options).decodeFromConstraints(
          // The back camera when there is one (it faces the product), and more pixels so thin bars stay readable
          { video: { facingMode: "environment", width: { ideal: 1280 }, height: { ideal: 720 } } },
          video,
          (result) => {
            if (!result || finished) return;
            if (!continuous) stop();
            onScanRef.current(result.getText());
          },
        );
      })
      .then((started) => {
        controls = started;
        // The modal may have closed while the camera was starting
        if (finished) started.stop();
      })
      .catch((failure: unknown) => setError(cameraErrorText(failure, window.isSecureContext)));

    return stop;
  }, [continuous]);

  if (error) return <Alert type="error" showIcon title={error} />;

  return (
    <div className="camera-reader">
      <div ref={previewRef} />
      <p className="muted">Pon el código de barras frente a la cámara: se lee solo, sin tomar foto.</p>
    </div>
  );
}

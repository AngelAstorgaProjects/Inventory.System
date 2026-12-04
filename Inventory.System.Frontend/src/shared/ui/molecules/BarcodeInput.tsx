import { Input } from "antd";
import { BarcodeScanButton } from "./BarcodeScanButton";

type BarcodeInputProps = {
  // Given by Form.Item
  value?: string;
  onChange?: (value: string) => void;
  placeholder?: string;
};

// Text input for a barcode: type it or read it with the camera.
export function BarcodeInput({ value, onChange, placeholder }: BarcodeInputProps) {
  return (
    <Input
      value={value}
      placeholder={placeholder}
      onChange={(event) => onChange?.(event.target.value)}
      suffix={<BarcodeScanButton compact label="Escanear con la cámara" onScan={(code) => onChange?.(code)} />}
    />
  );
}

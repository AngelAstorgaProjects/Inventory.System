import { CashShiftStatus, type CashShift } from "../../../shared/types/cash.types";
import { ClosingResultText } from "./ClosingResultText";

// Result of a closed shift, or that it is still open
export function ShiftOutcome({ shift }: { shift: CashShift }) {
  if (shift.status === CashShiftStatus.Open || shift.result === null || shift.difference === null) {
    return <strong className="positive">Abierto</strong>;
  }
  return <ClosingResultText result={shift.result} difference={shift.difference} />;
}

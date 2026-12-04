import type { CashClosingResult } from "../../../shared/types/cash.types";
import { closingResultText } from "../form/config";

const resultClass: Record<string, string> = { Balanced: "positive", Shortage: "negative", Surplus: "out-of-stock" };

export function ClosingResultText({ result, difference }: { result: CashClosingResult; difference: number }) {
  return <strong className={resultClass[result]}>{closingResultText(result, difference)}</strong>;
}

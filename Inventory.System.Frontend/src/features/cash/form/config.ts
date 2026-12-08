import type { Rule } from "antd/es/form";
import type { CashClosingResult } from "../../../shared/types/cash.types";
import { money } from "../../../shared/format.ts";

// Same limits as the CashShift entity and DECIMAL(10, 2) in the API.
export const amountMax = 99_999_999.99;

export const shiftAlreadyOpenCode = "cash.shift_already_open";
export const shiftAlreadyClosedCode = "cash.shift_already_closed";
export const notShiftOwnerCode = "cash.not_shift_owner";

export type OpenShiftFormValues = { openingBalance: number };
export type CloseShiftFormValues = { countedCash: number };

// Cents keep the sums exact: 0.1 + 0.2 in floating point is not 0.3
const toCents = (amount: number) => Math.round(amount * 100);

// Same rule as the API (RN-008): expected = opening + cash sales; difference = counted − expected.
// The form shows it while typing; the API computes it again on save.
export function closingPreview(openingBalance: number, cashSalesTotal: number, countedCash: number) {
  const expectedCents = toCents(openingBalance) + toCents(cashSalesTotal);
  const differenceCents = toCents(countedCash) - expectedCents;
  // String values instead of CashClosingResult.X: the node test runner cannot load TypeScript enums
  const result = (differenceCents === 0 ? "Balanced" : differenceCents < 0 ? "Shortage" : "Surplus") as CashClosingResult;
  return { expectedCash: expectedCents / 100, difference: differenceCents / 100, result };
}

export function closingResultText(result: CashClosingResult, difference: number) {
  if (result === "Balanced") return "Caja cuadrada";
  return `${result === "Shortage" ? "Faltante" : "Sobrante"} de ${money(Math.abs(difference))}`;
}

function amountRules(required: string, label: string): Rule[] {
  return [
    { required: true, message: required },
    { type: "number", min: 0, max: amountMax, message: `${label} debe estar entre $0.00 y $99,999,999.99.` },
    {
      validator: async (_, amount?: number) => {
        if (typeof amount === "number" && toCents(amount) / 100 !== amount) throw new Error(`${label} admite como máximo dos decimales.`);
      },
    },
  ];
}

export const cashFormRules = {
  openingBalance: amountRules("Escribe el fondo inicial; captura 0 si abres sin efectivo.", "El fondo inicial"),
  countedCash: amountRules("Escribe el efectivo contado.", "El efectivo contado"),
};

export const cashFormText = {
  openTitle: "Abrir turno",
  openButton: "Abrir turno",
  opened: "Turno de caja abierto.",
  openNote: "Captura 0 si abres el turno sin efectivo.",
  closeTitle: "Cerrar turno",
  closeButton: "Confirmar cierre",
  closed: (text: string) => `Cierre registrado: ${text}.`,
  pendingSales: "Este dispositivo tiene ventas de este turno sin sincronizar. Envíalas antes de cerrar.",
  closeNote: "El cierre es definitivo y guarda tu usuario y la fecha.",
};

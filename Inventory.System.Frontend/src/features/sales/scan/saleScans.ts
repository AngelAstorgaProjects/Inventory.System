import { ApiError, apiStream, toQueryString } from "../../../shared/api/apiRequest.ts";
import { readServerEvents } from "../../../shared/api/serverEvents.ts";
import { errorText } from "../../../shared/format.ts";
import { unreachable } from "../../offline/connection.ts";
import { scansPath } from "../salesApi.ts";

// The API sends something every 15 seconds: three missed signals mean that the connection is dead
const listenTimes = { retryMs: 1_000, maxRetryMs: 30_000, silenceMs: 45_000 };

// Origin of the API when the proxy of the host holds the events (ADR-029). Empty: the same origin as the app
const streamOrigin: string = import.meta.env?.VITE_SCANS_ORIGIN ?? "";

// The camera reads a barcode many times while it is in view: it counts again only after quietMs without being read
export function createScanFilter(quietMs = 1_000) {
  const lastSeen = new Map<string, number>();
  return (barcode: string, now: number) => {
    const seen = lastSeen.get(barcode);
    lastSeen.set(barcode, now);
    return seen === undefined || now - seen >= quietMs;
  };
}

export const scanErrorText = (error: unknown) =>
  unreachable(error) ? "No se sabe si llegó. Revisa la venta en la computadora antes de escanearlo otra vez." : errorText(error);

function pause(ms: number, signal: AbortSignal) {
  return new Promise<void>((resolve) => {
    const finish = () => {
      clearTimeout(timer);
      signal.removeEventListener("abort", finish);
      resolve();
    };
    const timer = setTimeout(finish, ms);
    signal.addEventListener("abort", finish);
  });
}

// Gets the barcodes that this user scans on the phone, and connects again when the connection ends.
// Resolves when the signal aborts or the session is no longer valid. A failure here never stops the sale.
export async function listenToScans(onScan: (barcode: string) => void, signal: AbortSignal, times = listenTimes) {
  let wait = times.retryMs;
  // Given by the API the first time: with two open tabs, the one that connects again must not take the barcodes of the newest
  let openedAt: string | undefined;
  while (!signal.aborted) {
    const connection = new AbortController();
    const close = () => connection.abort();
    signal.addEventListener("abort", close);
    let silence = setTimeout(close, times.silenceMs);
    try {
      for await (const { event, data } of readServerEvents(await apiStream(streamOrigin + scansPath + toQueryString({ openedAt }), connection.signal))) {
        clearTimeout(silence);
        silence = setTimeout(close, times.silenceMs);
        if (event === "ready") {
          wait = times.retryMs;
          openedAt = data;
        }
        if (event === "scan") onScan(data);
      }
    } catch (error) {
      if (error instanceof ApiError && (error.status === 401 || error.status === 403)) return;
    } finally {
      clearTimeout(silence);
      signal.removeEventListener("abort", close);
    }
    if (signal.aborted) return;
    await pause(wait, signal);
    wait = Math.min(wait * 2, times.maxRetryMs);
  }
}

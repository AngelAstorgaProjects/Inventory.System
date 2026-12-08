import { ApiError, apiStream } from "../../../shared/api/apiRequest.ts";
import { readServerEvents } from "../../../shared/api/serverEvents.ts";
import { scansPath } from "../salesApi.ts";

// The API sends something every 15 seconds: three missed signals mean that the connection is dead
const listenTimes = { retryMs: 1_000, maxRetryMs: 30_000, silenceMs: 45_000 };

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
  while (!signal.aborted) {
    const connection = new AbortController();
    const close = () => connection.abort();
    signal.addEventListener("abort", close);
    let silence = setTimeout(close, times.silenceMs);
    try {
      for await (const { event, data } of readServerEvents(await apiStream(scansPath, connection.signal))) {
        clearTimeout(silence);
        silence = setTimeout(close, times.silenceMs);
        if (event === "ready") wait = times.retryMs;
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

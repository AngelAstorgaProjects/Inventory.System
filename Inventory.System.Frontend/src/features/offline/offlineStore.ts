import { useSyncExternalStore } from "react";
import type { ProductListItem } from "../../shared/types/product.types";
import type { User } from "../../shared/types/user.types";
import { UserRole } from "../../shared/types/user.types";
import { getOpenCashShift } from "../cash/cashApi";
import { searchProducts } from "../discrepancies/count/config";
import { getActiveProducts } from "../discrepancies/stockCountsApi";
import { getProducts } from "../products/productsApi";
import { registerOfflineSale } from "../sales/salesApi";
import { unreachable, withTimeout } from "./connection";
import { offlineDb, type KnownShift, type PendingSale } from "./offlineDb";
import { availableProducts, sendPending } from "./offlineSales";

export type OfflineSnapshot = {
  /** The last request got no answer. */
  offline: boolean;
  syncing: boolean;
  pending: PendingSale[];
  catalogAt?: number;
};

// How long a person waits for the server before this device answers
export const answerTimeoutMs = 10_000;
const checkEveryMs = 60_000;
const catalogMaxAgeMs = 5 * 60_000;
// Longer than a sale waits: nobody is in front of the customer, and the server may be starting
const syncTimeoutMs = 60_000;

let snapshot: OfflineSnapshot = { offline: typeof navigator !== "undefined" && !navigator.onLine, syncing: false, pending: [] };
const listeners = new Set<() => void>();
const channel = new BroadcastChannel("offline");
// The tabs share the connection too: the one that syncs tells the others that it is back
channel.onmessage = ({ data }: MessageEvent<boolean>) => {
  update({ offline: data });
  void readDevice();
};

function update(change: Partial<OfflineSnapshot>) {
  snapshot = { ...snapshot, ...change };
  listeners.forEach((listener) => listener());
}

async function readDevice() {
  try {
    const [pending, catalogAt] = await Promise.all([offlineDb.getPending(), offlineDb.getCatalogAt()]);
    update({ pending, catalogAt });
  } catch {
    // Without a device database the app works only with a connection
  }
}

// After any change of the device database: this tab and the others show it
export async function reloadOffline() {
  await readDevice();
  channel.postMessage(snapshot.offline);
}

export function reportUnreachable() {
  if (snapshot.offline) return;
  update({ offline: true });
  channel.postMessage(true);
}

export const isOffline = () => snapshot.offline;

export function useOffline() {
  return useSyncExternalStore(
    (listener) => {
      listeners.add(listener);
      return () => listeners.delete(listener);
    },
    () => snapshot,
  );
}

// What the server says, or what this device knows when it does not answer
async function serverOrDevice<T>(server: () => Promise<T>, device: () => Promise<T>, signal?: AbortSignal) {
  if (!snapshot.offline) {
    try {
      return await withTimeout(server(), answerTimeoutMs);
    } catch (error) {
      // A cancelled search is not a connection problem
      if (signal?.aborted || !unreachable(error)) throw error;
      reportUnreachable();
    }
  }
  return device();
}

// The catalog of this device with the stock left to sell
export async function deviceProducts() {
  const [products, pending] = await Promise.all([offlineDb.getProducts(), offlineDb.getPending()]);
  return availableProducts(products, pending);
}

export function findProducts(text: string, signal?: AbortSignal): Promise<ProductListItem[]> {
  return serverOrDevice(
    async () => (await getProducts({ page: 1, pageSize: 10, search: text, isActive: true }, signal)).items,
    async () => searchProducts(await deviceProducts(), text).slice(0, 10),
    signal,
  );
}

// Without a device database, selling with a connection works the same
export const rememberShift = (shift: KnownShift | null) =>
  offlineDb.setShift(shift && { id: shift.id, openedAt: shift.openedAt }).catch(() => undefined);

export function findShift(): Promise<KnownShift | null> {
  return serverOrDevice(async () => {
    const shift = await getOpenCashShift();
    await rememberShift(shift);
    return shift;
  }, offlineDb.getShift);
}

// Sends the pending sales and then downloads the catalog and the open shift: the other order would give back the units just sold.
// Only one tab at a time; a call while another one works does nothing.
export async function sync(user: User) {
  await navigator.locks.request("offline-sync", { ifAvailable: true }, async (lock) => {
    if (!lock) return;
    update({ syncing: true });
    try {
      await sendPending(offlineDb, { id: user.id, isAdmin: user.role === UserRole.Administrator }, (sale) =>
        withTimeout(registerOfflineSale(sale), syncTimeoutMs),
      );
      const [products, shift] = await withTimeout(Promise.all([getActiveProducts(), getOpenCashShift()]), syncTimeoutMs);
      update({ offline: false });
      await offlineDb.replaceProducts(products, Date.now());
      await rememberShift(shift);
      // Not after a logout: the user must stay forgotten
      if ((await offlineDb.getUser())?.user.id === user.id) await offlineDb.setUser({ user, lastContactAt: Date.now() });
    } catch (error) {
      // An error of the device database (DOMException) is not a connection problem: the next request will tell.
      // Without this, a browser that cannot save would never try the server again.
      update({ offline: !(error instanceof DOMException) && unreachable(error) });
    } finally {
      update({ syncing: false });
      await reloadOffline();
    }
  });
}

// Keeps this device in sync while the user works. Returns the cleanup.
export function startSync(user: User) {
  const start = () => void sync(user);
  const check = () => {
    const waiting = snapshot.offline || snapshot.pending.some((sale) => !sale.rejected);
    const oldCatalog = Date.now() - (snapshot.catalogAt ?? 0) >= catalogMaxAgeMs;
    if (waiting || (oldCatalog && document.visibilityState === "visible")) start();
  };
  void readDevice().then(start);
  const timer = setInterval(check, checkEveryMs);
  window.addEventListener("online", start);
  window.addEventListener("offline", reportUnreachable);
  return () => {
    clearInterval(timer);
    window.removeEventListener("online", start);
    window.removeEventListener("offline", reportUnreachable);
  };
}

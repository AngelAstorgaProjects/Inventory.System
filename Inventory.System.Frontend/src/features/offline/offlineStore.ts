import { useSyncExternalStore } from "react";
import type { User } from "../../shared/types/user.types";
import { UserRole } from "../../shared/types/user.types";
import { getOpenCashShift } from "../cash/cashApi";
import { getActiveProducts } from "../discrepancies/stockCountsApi";
import { registerOfflineSale } from "../sales/salesApi";
import { unreachable, withTimeout } from "./connection";
import { offlineDb, type PendingSale } from "./offlineDb";
import { sendPending } from "./offlineSales";

export type OfflineSnapshot = {
  /** The last request got no answer. */
  offline: boolean;
  syncing: boolean;
  pending: PendingSale[];
  catalogAt?: number;
};

const checkEveryMs = 60_000;
const catalogMaxAgeMs = 5 * 60_000;
// Longer than a sale waits: nobody is in front of the customer, and the server may be starting
const syncTimeoutMs = 60_000;

let snapshot: OfflineSnapshot = { offline: typeof navigator !== "undefined" && !navigator.onLine, syncing: false, pending: [] };
const listeners = new Set<() => void>();
const channel = new BroadcastChannel("offline");
channel.onmessage = () => void readDevice();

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
  channel.postMessage(null);
}

export function reportUnreachable() {
  if (!snapshot.offline) update({ offline: true });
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
      await offlineDb.setShift(shift && { id: shift.id, openedAt: shift.openedAt });
      // Not after a logout: the user must stay forgotten
      if ((await offlineDb.getUser())?.user.id === user.id) await offlineDb.setUser({ user, lastContactAt: Date.now() });
    } catch (error) {
      // An error of the device database says nothing about the connection
      if (!(error instanceof DOMException)) update({ offline: unreachable(error) });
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

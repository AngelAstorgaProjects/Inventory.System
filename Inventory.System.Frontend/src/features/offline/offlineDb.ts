import type { ProductListItem } from "../../shared/types/product.types";
import type { User } from "../../shared/types/user.types";

// A sale charged without a connection. The API request and what the list of pending sales shows.
// It can be sent after an update of the app: a change here must still read the ones already saved.
export type PendingSale = {
  id: string;
  sellerUserId: number;
  sellerName: string;
  cashShiftId: string;
  soldAt: string;
  amountReceived: number;
  items: { productId: number; productName: string; quantity: number; unitPrice: number }[];
  // The last answer of the server about this sale. rejected: it will never accept it
  error?: string;
  rejected?: boolean;
};

export type KnownShift = { id: string; openedAt: string };
export type RememberedUser = { user: User; lastContactAt: number };
type Units = { productId: number; quantity: number }[];

// What this device keeps to sell without a connection
export interface OfflineDb {
  /** Oldest first. */
  getPending(): Promise<PendingSale[]>;
  /** Resolves when the sale is saved on disk. */
  addPending(sale: PendingSale): Promise<void>;
  setPendingError(id: string, error: string, rejected: boolean): Promise<void>;
  removePending(id: string): Promise<void>;
  /** The server has the sale: removes it and takes its units from the catalog, both or none. */
  confirmPending(sale: PendingSale): Promise<void>;
  subtractStock(items: Units): Promise<void>;
  getProducts(): Promise<ProductListItem[]>;
  replaceProducts(products: ProductListItem[], at: number): Promise<void>;
  getCatalogAt(): Promise<number | undefined>;
  getShift(): Promise<KnownShift | null>;
  setShift(shift: KnownShift | null): Promise<void>;
  getUser(): Promise<RememberedUser | undefined>;
  setUser(user: RememberedUser | null): Promise<void>;
}

type StoreName = "products" | "pendingSales" | "state";

let connection: Promise<IDBDatabase> | null = null;

function open() {
  connection ??= new Promise<IDBDatabase>((resolve, reject) => {
    const request = indexedDB.open("easysell", 1);
    request.onupgradeneeded = () => {
      request.result.createObjectStore("products", { keyPath: "id" });
      request.result.createObjectStore("pendingSales", { keyPath: "id" });
      request.result.createObjectStore("state");
    };
    request.onerror = () => reject(request.error);
    request.onsuccess = () => {
      const db = request.result;
      const forget = () => {
        connection = null;
      };
      // Safari closes it in the background; another tab may need to upgrade it
      db.onclose = forget;
      db.onversionchange = () => {
        db.close();
        forget();
      };
      resolve(db);
    };
  }).catch((error: unknown) => {
    connection = null;
    throw error;
  });
  return connection;
}

// Runs work in one transaction. Resolves only when it is complete, with the result of the request work returned.
async function run<T = void>(stores: StoreName[], mode: IDBTransactionMode, work: (transaction: IDBTransaction) => IDBRequest<T> | void) {
  const db = await open();
  return new Promise<T>((resolve, reject) => {
    // strict: complete means written to disk, not only handed to the system
    const transaction = db.transaction(stores, mode, { durability: "strict" });
    const request = work(transaction);
    transaction.oncomplete = () => resolve((request as IDBRequest<T> | undefined)?.result as T);
    transaction.onabort = () => reject(transaction.error ?? new DOMException("No se pudo guardar en este dispositivo.", "AbortError"));
  });
}

function subtract(transaction: IDBTransaction, items: Units) {
  const products = transaction.objectStore("products");
  for (const { productId, quantity } of items) {
    const request = products.get(productId) as IDBRequest<ProductListItem | undefined>;
    request.onsuccess = () => {
      const product = request.result;
      if (product) products.put({ ...product, stockQuantity: product.stockQuantity - quantity });
    };
  }
}

const getState = <T>(key: string) => run<T | undefined>(["state"], "readonly", (transaction) => transaction.objectStore("state").get(key));

const setState = (key: string, value: unknown) =>
  run(["state"], "readwrite", (transaction) => {
    transaction.objectStore("state").put(value, key);
  });

export const offlineDb: OfflineDb = {
  async getPending() {
    const sales = await run<PendingSale[]>(["pendingSales"], "readonly", (transaction) => transaction.objectStore("pendingSales").getAll());
    return sales.sort((a, b) => a.soldAt.localeCompare(b.soldAt));
  },
  addPending: (sale) =>
    run(["pendingSales"], "readwrite", (transaction) => {
      transaction.objectStore("pendingSales").put(sale);
    }),
  setPendingError: (id, error, rejected) =>
    run(["pendingSales"], "readwrite", (transaction) => {
      const sales = transaction.objectStore("pendingSales");
      const request = sales.get(id) as IDBRequest<PendingSale | undefined>;
      request.onsuccess = () => {
        if (request.result) sales.put({ ...request.result, error, rejected });
      };
    }),
  removePending: (id) =>
    run(["pendingSales"], "readwrite", (transaction) => {
      transaction.objectStore("pendingSales").delete(id);
    }),
  confirmPending: (sale) =>
    run(["pendingSales", "products"], "readwrite", (transaction) => {
      const sales = transaction.objectStore("pendingSales");
      const request = sales.getKey(sale.id);
      request.onsuccess = () => {
        // Already confirmed: its units were taken then
        if (request.result === undefined) return;
        sales.delete(sale.id);
        subtract(transaction, sale.items);
      };
    }),
  subtractStock: (items) => run(["products"], "readwrite", (transaction) => subtract(transaction, items)),
  getProducts: () => run<ProductListItem[]>(["products"], "readonly", (transaction) => transaction.objectStore("products").getAll()),
  replaceProducts: (products, at) =>
    run(["products", "state"], "readwrite", (transaction) => {
      const store = transaction.objectStore("products");
      store.clear();
      products.forEach((product) => store.put(product));
      transaction.objectStore("state").put(at, "catalogAt");
    }),
  getCatalogAt: () => getState<number>("catalogAt"),
  getShift: async () => (await getState<KnownShift | null>("shift")) ?? null,
  setShift: (shift) => setState("shift", shift),
  getUser: async () => (await getState<RememberedUser | null>("user")) ?? undefined,
  setUser: (user) => setState("user", user),
};

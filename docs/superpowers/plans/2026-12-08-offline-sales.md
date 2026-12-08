# Ventas sin conexión: plan de implementación

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** cobrar sin red en un turno ya abierto y registrar esas ventas en el servidor, sin perderlas ni duplicarlas.

**Architecture:** el dispositivo genera el UUID de cada venta. Si el servidor no responde, la guarda en IndexedDB y después la envía a `POST /api/sales/offline`, que acepta el precio cobrado, un turno cerrado y existencias negativas. Un service worker permite abrir la aplicación sin red.

**Tech Stack:** .NET 10, Npgsql con funciones SQL, Flyway, React, Ant Design, IndexedDB y service worker. Sin dependencias nuevas.

**Spec:** [docs/superpowers/specs/2026-12-08-offline-sales-design.md](../specs/2026-12-08-offline-sales-design.md)

## Global Constraints

- La venta con red conserva todas sus reglas: precio del servidor, turno abierto y existencias suficientes.
- Esperas: 10 segundos por venta, 12 horas de uso sin contacto con el servidor, catálogo cada 5 minutos, reintento cada minuto y páginas de 100 productos.
- Orden de bloqueos (ADR-024): turno y después productos por `id`.
- `/api` nunca pasa por la caché. No se guardan tokens ni contraseñas en el dispositivo.
- Comentarios del código en inglés; interfaz, errores y documentación en español.
- `CancellationToken` solo en lecturas pesadas. Los repositorios solo capturan SqlStates de negocio. No se registran entidades en el log.
- Modelos en `Application/Common/Models`; contratos en `Api/Contracts`.
- Commits locales, sin `Co-Authored-By` ni otra atribución. No hacer push.

**Comandos**, desde la raíz en Git Bash:

| Nombre | Comando |
| --- | --- |
| `MIGRATE` | `bash Inventory.System.Database/tools/flyway.sh migrate --environment test` |
| `TEST <filtro>` | `dotnet test Inventory.System.Backend/Inventory.System.Tests --artifacts-path "$TEMP/easysell-artifacts" --filter "<filtro>"` |
| `WEB` | `pnpm --dir Inventory.System.Frontend lint && pnpm --dir Inventory.System.Frontend test && pnpm --dir Inventory.System.Frontend build` |

## Review Focus

1. La respuesta se pierde, el usuario edita la venta y reintenta: no se cobra dos veces ni se devuelve otra venta como si fuera esta (tareas 1 y 6).
2. Una venta que el servidor siempre rechaza no detiene a las demás (tarea 5).
3. Queda una venta de otro usuario, o una rechazada: se puede cerrar sesión para que entre quien la resuelva (tarea 6).
4. La red parece activa pero no responde: la aplicación abre y cobra sin quedarse cargando (tareas 4 y 6).
5. IndexedDB falla o está lleno: la venta nunca se muestra como cobrada (tarea 6).

## Archivos

| Capa | Crear | Modificar |
| --- | --- | --- |
| Base | Una migración `alter` (`offline_sales`) | `R__create_sale`, `R__create_sale_item`, `R__get_sale_by_id`, `R__get_sale_items_by_sale_id`, `R__get_paginated_sales`, `R__get_cash_shift_by_id`, `R__get_open_cash_shift`, `R__get_paginated_cash_shifts` |
| Domain | `Entities/OfflineSaleInfo.cs` | `Sale`, `SaleItem`, `StockMovement`, `StockCountItem` |
| Application | `SaleModels/RegisterOfflineSaleCommand.cs` | `SaleService` y su interfaz, `SaleErrors`, modelos de venta y turno |
| Api | — | `SaleContracts`, `SalesController` |
| Frontend | `features/offline/{offlineDb,offlineSales,offlineStore,connection}.ts`, `features/offline/PendingSales.tsx`, `features/sales/SaleMarks.tsx`, `buildFiles.ts` | `sw.js`, `vite.config.ts`, `main.tsx`, sesión, ventas, caja, conteo, `StockText`, `DashboardPage`, `ProductPicker` |

## Preparación

- [ ] `git fetch` y crear `feature/offline-sales` desde `origin/develop`; el `develop` local está atrasado. Conservar el diseño y este plan, aún sin commit.
- [ ] Ejecutar `MIGRATE`, `TEST FullyQualifiedName~Tests` y `WEB`. Anotar lo que ya falle. `ReportCalendarTests` puede fallar hasta integrar `fix/report-calendar-test`.
- [ ] Commit: `docs: add the design and the plan of the offline sales`.

---

### Task 1: UUID en la venta con red

**Files:** `R__create_sale.sql`, `Sale.cs`, `RegisterSaleCommand.cs`, `SaleService.cs`, `SaleErrors.cs`, `SaleRepository.cs`, `SaleContracts.cs`, `sale.types.ts`, `register/config.ts`, `SaleRegister.tsx`. Pruebas: `SaleServiceTests`, `SaleContractsTests`, `SaleEntitiesTests`, `SalesTests`, `sales.test.mjs`.

**Produces:**

- `Sale(Guid id, int userId, Guid cashShiftId, IReadOnlyList<SaleItem> items, decimal amountReceived)`; rechaza `Guid.Empty`.
- `RegisterSaleCommand(Guid Id, IReadOnlyList<SaleLine> Lines, decimal ExpectedTotal, decimal AmountReceived)`.
- `create_sale(p_id UUID, …)`, con los demás parámetros como hoy.
- `SaleErrors.IdAlreadyUsed`: código `sale.id_already_used`, conflicto, "Esta venta ya se registró con otros datos. Revisa el historial antes de cobrar de nuevo."
- `SaleService.FindRegisteredAsync(Guid id, int sellerId, decimal total, IReadOnlyList<SaleLine> lines) : Task<Result<RegisteredSale>?>`, privado. `null` si no existe; la venta original si coinciden vendedor, total, productos y cantidades (sin importar el orden); si no, `IdAlreadyUsed`.
- `toSaleRequest(id: string, lines: SaleLine[], amountReceived: number): RegisterSaleRequest`.

- [ ] **Step 1: Pruebas que fallan.** `SellAsync` de `SalesTests` recibe un `Guid? id = null` y envía uno nuevo si falta. Agregar:

| Prueba de integración | Comprueba |
| --- | --- |
| `Register_TheSameIdTwice_ReturnsTheFirstSale_AndChargesOnce` | Dos `201` con el mismo `saleNumber`; una venta; existencias descontadas una vez |
| `Register_TheSameIdAtTheSameTime_ChargesOnce` | Cinco peticiones con `Task.WhenAll`: todas `201`, una venta |
| `Register_TheSameIdAfterTheShiftClosed_ReturnsTheFirstSale` | `201` con el mismo folio |
| `Register_TheSameIdWithOtherProducts_Returns409` | Mismo total, otro producto: `sale.id_already_used` |

  En `SaleContractsTests`: sin `id` o con `Guid.Empty` la petición es inválida. En `sales.test.mjs`: `toSaleRequest` incluye el `id`.

- [ ] **Step 2:** `TEST FullyQualifiedName~Sales`. Esperado: fallan las nuevas.
- [ ] **Step 3: SQL.** Agregar `DROP FUNCTION IF EXISTS create_sale(INT, UUID, SMALLINT, NUMERIC, NUMERIC, NUMERIC);` antes de la función, como en `R__lock_products_stock.sql`, e insertar `p_id`.
- [ ] **Step 4: Backend.** En `RegisterSaleAsync`, llamar a `FindRegisteredAsync` después de `LockOpenShiftAsync` y **antes** de devolver `NoOpenShift`. Usa `GetSaleByIdAsync`. Un reenvío se mide como `replayed` y no envía avisos.
- [ ] **Step 5: Frontend.** `SaleRegister` guarda `saleId` con `crypto.randomUUID()`. Lo cambia solo al registrar la venta o al vaciarla; **editar las partidas no lo cambia**.
- [ ] **Step 6:** `MIGRATE`, `TEST FullyQualifiedName~Sales`, `WEB`. Esperado: todo pasa.
- [ ] **Step 7: Commit** `feat: make registering a sale idempotent`.

### Task 2: Existencias negativas

**Files:** migración creada con `bash Inventory.System.Database/tools/new-sql.sh migration offline_sales --operation alter`; `StockMovement.cs`, `StockCountItem.cs`, `SaleErrors.cs`, `SaleService.cs`; `StockText.tsx`, `DashboardPage.tsx`, `StockCountForm.tsx`, `register/config.ts`. Pruebas: `StockMovementTests`, `StockCountTests`, `SalesTests`, `sales.test.mjs`, y las de integración de inventario y conteos.

**Produces:** la migración completa, que también usa la tarea 3:

```sql
ALTER TABLE products DROP CONSTRAINT ck_products_stock_nonnegative;

-- Only a sale or an entry can leave negative stock: an adjustment sets what was counted
ALTER TABLE stock_movements
    DROP CONSTRAINT ck_stock_movements_previous_stock_nonnegative,
    DROP CONSTRAINT ck_stock_movements_new_stock_nonnegative,
    ADD CONSTRAINT ck_stock_movements_new_stock_valid CHECK (new_stock >= 0 OR movement_type IN (0, 2));

ALTER TABLE stock_count_items DROP CONSTRAINT ck_stock_count_items_expected_stock_nonnegative;

-- synced_at and catalog_price are null for sales registered online
ALTER TABLE sales
    ADD COLUMN synced_at TIMESTAMPTZ,
    ADD COLUMN has_inactive_product BOOLEAN NOT NULL DEFAULT FALSE,
    ADD COLUMN sold_at_adjusted BOOLEAN NOT NULL DEFAULT FALSE;

ALTER TABLE sale_items ADD COLUMN catalog_price NUMERIC(10, 2);
```

- [ ] **Step 1: Pruebas que fallan.**
  - `StockMovementTests`: venta `1 → -2` y entrada `-5 → -2` válidas; ajuste `-2 → 5` válido; `Adjustment_ToNegativeStock_Throws` se conserva; `Movement_WithNegativePreviousStock_Throws` se reemplaza.
  - `StockCountTests`: esperado `-2` válido; contado `-1` lanza excepción.
  - Integración, fijando `stock_quantity = -2` con SQL: entrada de 10 deja 8; ajuste a 5 deja 5; un conteo de 0 guarda diferencia 2.
  - `SalesTests`: `Register_Online_WithNegativeStock_Returns409_AndSavesNothing`, con el mensaje "quedan 0 uds.".
  - `sales.test.mjs`: `saleText.overStock(-2)` es "Solo hay 0 uds. registradas."
- [ ] **Step 2:** `TEST "FullyQualifiedName~Sales|FullyQualifiedName~Inventory|FullyQualifiedName~StockCount"`. Esperado: fallan las nuevas.
- [ ] **Step 3:** Escribir la migración y las reglas de las entidades. `InsufficientStock` y `overStock` muestran como mínimo 0. El aviso de agotado se envía si `PreviousStock > 0` y `NewStock <= 0`.
- [ ] **Step 4: Pantallas.** `StockText` y el panel de inicio muestran `Por revisar (-2)` con la clase de agotado. La casilla "Cuadra" se desactiva con existencias negativas.
- [ ] **Step 5:** `MIGRATE`, las pruebas del paso 2 y `WEB`. Esperado: todo pasa.
- [ ] **Step 6: Commit** `feat: allow negative stock from sales and entries`.

### Task 3: API de ventas sin conexión y sus marcas

**Files:** las ocho funciones SQL de la tabla, `OfflineSaleInfo.cs`, `Sale.cs`, `SaleItem.cs`, `RegisterOfflineSaleCommand.cs`, `SaleService.cs`, `ISaleService.cs`, `SaleErrors.cs`, `SaleDetail.cs`, `SaleListItem.cs`, `CashShiftDetail.cs`, los repositorios de ventas y caja, `SaleContracts.cs`, `SalesController.cs`; en el frontend, `SaleMarks.tsx`, `SaleDetailModal.tsx`, `list/config.tsx`, `SaleCard.tsx`, `ShiftDetailModal.tsx` y los tipos. Pruebas: crear `Integration/Sales/OfflineSalesTests.cs` con `[Collection(CashTests.Collection)]`, y ampliar las unitarias.

**Consumes:** `FindRegisteredAsync` y la migración.

**Produces:**

```csharp
// Domain
public record OfflineSaleInfo(DateTimeOffset SoldAt, bool SoldAtAdjusted, bool HasInactiveProduct)
{
    public static (DateTimeOffset SoldAt, bool Adjusted) FitToShift(
        DateTimeOffset soldAt, DateTimeOffset openedAt, DateTimeOffset? closedAt, DateTimeOffset now);
}
// Sale: last parameter OfflineSaleInfo? offline = null. SaleItem: last parameter decimal? catalogPrice = null.

// Application
public record OfflineSaleLine(int ProductId, int Quantity, decimal UnitPrice);
public record RegisterOfflineSaleCommand(Guid Id, Guid CashShiftId, int SellerUserId, DateTimeOffset SoldAt,
    IReadOnlyList<OfflineSaleLine> Lines, decimal AmountReceived);
Task<Result<RegisteredSale>> RegisterOfflineSaleAsync(RegisterOfflineSaleCommand command, int currentUserId, bool isAdministrator);
```

- `POST /api/sales/offline`, con los mismos roles que la venta y respuesta `201` con `RegisteredSale`. Cuerpo: `id`, `cashShiftId`, `sellerUserId`, `soldAt`, `amountReceived`, `items[{ productId, quantity, unitPrice }]`, todos obligatorios, con los límites de la venta con red.
- `SaleErrors.NotSeller`: `sale.not_seller`, `Forbidden`, "Solo quien hizo la venta o un administrador puede sincronizarla."
- `SaleListItem` y `SaleDetail` agregan `SyncedAt`, `IsLate`, `HasPriceChange`, `HasInactiveProduct`, `SoldAtAdjusted`. `SaleDetailItem` agrega `CatalogPrice`.
- `CashShiftDetail` agrega `LateSalesCount` y `LateSalesTotal`.

- [ ] **Step 1: Pruebas unitarias que fallan.** `FitToShift`: dentro del turno no cambia; antes de abrir usa `openedAt`; después de cerrar usa `closedAt`; futura con turno abierto usa `now`. Solo el primer caso devuelve `Adjusted = false`.
- [ ] **Step 2: Pruebas de integración que fallan:**

| Prueba | Comprueba |
| --- | --- |
| `Offline_SavesTheSaleAtItsTime_AndTheMovementAtTheSyncTime` | `sales.created_at` es `soldAt`, dentro del turno; `synced_at` y la fecha del movimiento son actuales |
| `Offline_MoreThanTheStock_LeavesItNegative` | Existencias 1, venta de 3: `-2` y movimiento `1>-2` |
| `Offline_KeepsTheChargedPrice_AndMarksTheChange` | Cobrado 10, catálogo 12: `price` 10, `catalogPrice` 12, `hasPriceChange` |
| `Offline_AnInactiveProduct_IsSavedAndMarked` | `201` y `hasInactiveProduct` |
| `Offline_InAClosedShift_IsLate_AndCountsInItsExpectedCash` | Fondo 100 y contado 110: diferencia 10 antes, 0 después; `lateSalesCount` 1, `lateSalesTotal` 10 |
| `Offline_InAClosedShift_WithAnotherOneOpen_DoesNotTouchTheOpenOne` | La venta queda en el turno indicado |
| `Offline_TheSameIdTwice_AndAtTheSameTime_ChargesOnce` | Un solo folio |
| `Offline_AfterTheOnlineSaleWithTheSameId_ReturnsIt` | El folio de la venta con red; existencias descontadas una vez |
| `Offline_OfAnotherSeller` | Encargado: `403 sale.not_seller`. Administrador: `201` con el vendedor original en la venta y el movimiento |
| `Offline_MissingShiftOrProduct_Returns404_AndSavesNothing` | `cash.shift_not_found` y el código actual de producto |
| `Offline_WithInvalidData_Returns400` | Sin `unitPrice`, precio negativo o de tres decimales, producto repetido, `id` vacío |
| `Offline_AmountBelowTheTotal_Returns409` | `sale.amount_received_too_low` |

- [ ] **Step 3:** `TEST FullyQualifiedName~Sales`. Esperado: fallan las nuevas.
- [ ] **Step 4: SQL.** `create_sale` agrega `p_sold_at TIMESTAMPTZ, p_has_inactive_product BOOLEAN, p_sold_at_adjusted BOOLEAN`: `created_at` es `COALESCE(p_sold_at, clock_timestamp())`, y `synced_at` es nulo si `p_sold_at` es nulo. `create_sale_item` agrega `p_catalog_price`. Las lecturas agregan las columnas de **Produces**:
  - `is_late` es `synced_at > closed_at`, falso sin cierre.
  - `has_price_change` es que exista una partida con `catalog_price <> price`.

  Cada función con otra firma o retorno borra la anterior. `get_open_cash_shift` debe declarar las columnas nuevas de `get_cash_shift_by_id`.
- [ ] **Step 5: Servicio.** Orden: comprobar vendedor, `LockCashShiftAsync`, `FindRegisteredAsync`, `GetCashShiftByIdAsync` (da la apertura y el cierre), `LockProductsStockAsync`, validar importe y escribir. Extraer de `RegisterSaleAsync` el guardado de venta, partidas y movimientos a `SaveAsync(Sale sale, IReadOnlyDictionary<int, LockedProductStock> products, List<string> soldOut)`, para usarlo en ambas. Medir como `registered_offline`. Inyectar `TimeProvider`. Convertir `soldAt` a UTC antes de Npgsql.
- [ ] **Step 6: Pantallas.** `SaleMarks` muestra "Sin conexión", "Tardía", "Precio distinto", "Producto inactivo" y "Hora ajustada" en la tabla, la tarjeta y el detalle. El detalle agrega la fecha de sincronización y, en cada partida con otro precio, "Catálogo: $12.00". El turno muestra "Ventas tardías: 1 · $10.00" solo si las hay.
- [ ] **Step 7:** `MIGRATE`, `TEST "FullyQualifiedName~Sales|FullyQualifiedName~Cash"`, `WEB`. Esperado: todo pasa.
- [ ] **Step 8: Commit** `feat: add the endpoint and the marks of offline sales`.

### Task 4: Abrir la aplicación sin red

**Files:** crear `buildFiles.ts`, `features/offline/offlineDb.ts`, `features/offline/connection.ts` y `tests/offline.test.mjs`; modificar `sw.js`, `vite.config.ts`, `tsconfig.node.json`, `main.tsx`, `index.html` (comentario), `pushNotifications.ts`, `SessionContext.tsx`.

**Produces:**

```ts
// offlineDb.ts: database "easysell", version 1; stores products (id), pendingSales (id), state (explicit key)
export type PendingSale = {
  id: string; sellerUserId: number; sellerName: string; cashShiftId: string; soldAt: string; amountReceived: number;
  items: { productId: number; productName: string; quantity: number; unitPrice: number }[];
  error?: string; rejected?: boolean;
};
export type KnownShift = { id: string; openedAt: string };
export type RememberedUser = { user: User; lastContactAt: number };
export interface OfflineDb {
  getPending(): Promise<PendingSale[]>;             // oldest first
  addPending(sale: PendingSale): Promise<void>;     // resolves on transaction complete, not on request success
  setPendingError(id: string, error: string, rejected: boolean): Promise<void>;
  removePending(id: string): Promise<void>;
  confirmPending(sale: PendingSale): Promise<void>; // one transaction: removes the sale and subtracts its units
  subtractStock(items: { productId: number; quantity: number }[]): Promise<void>;
  getProducts(): Promise<ProductListItem[]>;
  replaceProducts(products: ProductListItem[], at: number): Promise<void>; // one transaction
  getCatalogAt(): Promise<number | undefined>;
  getShift(): Promise<KnownShift | null>;
  setShift(shift: KnownShift | null): Promise<void>;
  getUser(): Promise<RememberedUser | undefined>;
  setUser(user: RememberedUser | null): Promise<void>;
}
export const offlineDb: OfflineDb;

// connection.ts
export const unreachable: (error: unknown) => boolean; // no status, or status 0, 502, 503 or 504
export function withTimeout<T>(work: Promise<T>, ms: number): Promise<T>; // rejects with ApiError status 0; never aborts
export const canUseOffline: (remembered: RememberedUser | undefined, now: number) => boolean; // up to 12 hours, inclusive
```

- [ ] **Step 1: Pruebas que fallan** en `offline.test.mjs`: `unreachable` con `TypeError`, 0, 502, 503 y 504 es verdadero, y con 400, 401, 409, 429 y 500 es falso; `withTimeout` con una promesa que no termina rechaza con estado 0; `canUseOffline` a las 12 horas es verdadero, un milisegundo después es falso, y con un último contacto en el futuro es falso.
- [ ] **Step 2:** `pnpm --dir Inventory.System.Frontend test`. Esperado: falla la importación.
- [ ] **Step 3:** Implementar los dos módulos.
- [ ] **Step 4: Service worker.** `sw.js` declara `const buildFiles = /* BUILD_FILES */ [];`. El plugin `buildFiles(): Plugin` reemplaza ese arreglo en `dist/sw.js` al terminar la compilación (`closeBundle`), con `/` y todos los archivos de `dist` salvo `sw.js` e `index.html`. Falla la compilación si no encuentra la marca.
  - `install`: guarda todo en una caché cuyo nombre depende de la lista. No llama a `skipWaiting`, para no quitar archivos a una pestaña abierta.
  - `activate`: borra las cachés anteriores de la aplicación y llama a `clients.claim()`.
  - `fetch`, solo `GET` del mismo origen y fuera de `/api`: las navegaciones van a la red y usan `/` de la caché si fallan, tardan 3 segundos o responden `5xx`; los archivos de `buildFiles` salen de la caché. Lo demás no se intercepta. Con la lista vacía (desarrollo) no se intercepta nada.
  - Se conservan `push` y `notificationclick`.
- [ ] **Step 5: Registro.** `main.tsx` registra `/sw.js` si el navegador lo admite y pide `navigator.storage?.persist?.()`; un fallo no impide abrir. `enablePushNotifications` usa `navigator.serviceWorker.ready`.
- [ ] **Step 6: Sesión.** Login y renovación correctos guardan `RememberedUser`. Al iniciar, si la renovación falla con `unreachable`, o pasan 10 segundos sin respuesta, entra el usuario recordado si `canUseOffline`. **La renovación no se cancela**, porque el servidor pudo rotar la cookie: si responde después, actualiza la sesión. Un `401` o cerrar sesión borra al usuario recordado, nunca la cola.
- [ ] **Step 7:** `WEB`. Comprobar que `dist/sw.js` incluye el archivo de ZXing. Con `vite preview`, abrir, cerrar la pestaña, detener el servidor y abrir otra vez: carga la aplicación.
- [ ] **Step 8: Commit** `feat(frontend): open the app without a connection`.

### Task 5: Catálogo, cola y envío

**Files:** crear `features/offline/offlineSales.ts` y `features/offline/offlineStore.ts`; modificar `salesApi.ts`, `sale.types.ts`. Prueba: `offline.test.mjs`, con una `OfflineDb` en memoria.

**Consumes:** `OfflineDb`, `unreachable`, `POST /api/sales/offline`.

**Produces:**

```ts
// salesApi.ts
export function registerOfflineSale(sale: PendingSale): Promise<RegisteredSale>; // sends only the fields of the contract

// offlineSales.ts (pure, the database and the API come as parameters)
export function availableProducts(products: ProductListItem[], pending: PendingSale[]): ProductListItem[];
export function searchProducts(products: ProductListItem[], text: string): ProductListItem[]; // name or barcode, ignores case, at most 10
export function failureOf(error: unknown): "stop" | "failed" | "rejected";
export function sendPending(db: OfflineDb, user: User, send: typeof registerOfflineSale): Promise<"done" | "stopped">;
export function downloadCatalog(db: OfflineDb, getPage: typeof getProducts, now: number): Promise<void>;

// offlineStore.ts
export type OfflineSnapshot = { offline: boolean; syncing: boolean; pending: PendingSale[]; catalogAt?: number };
export function useOffline(): OfflineSnapshot;       // useSyncExternalStore
export function reportUnreachable(): void;           // offline = true
export function reloadOffline(): Promise<void>;      // reads the database again and tells the other tabs
export function sync(user: User): Promise<void>;
export function startSync(user: User): () => void;   // returns the cleanup
```

`failureOf`: `stop` si es `unreachable`, 401, 408 o 429. `rejected` si es 400, u otro `4xx` con código de negocio. `failed` en lo demás, como 500 o un `404` sin código.

- [ ] **Step 1: Pruebas que fallan:**
  - Existencias 5 y pendientes de 3 y 1: quedan 1.
  - `sendPending` envía de la más antigua a la más nueva, solo las del usuario; un administrador envía todas.
  - Con 409 y con 500 guarda el error y envía la siguiente; solo 409 queda `rejected`. Con estado 0 se detiene y no cambia ninguna.
  - Una venta solo sale de la cola después de que `send` responde, y resta sus unidades del catálogo.
  - `downloadCatalog` pide páginas de 100 activos hasta completar el total; si falla la segunda, conserva el catálogo anterior.
  - El cuerpo enviado no incluye `sellerName`, `productName`, `error` ni `rejected`.
- [ ] **Step 2:** Ejecutarlas. Esperado: fallan.
- [ ] **Step 3: Implementar.** `sync` corre dentro de `navigator.locks.request("offline-sync", …)`: `sendPending`; si terminó, `downloadCatalog`, turno abierto y último contacto. Solo queda `offline` cuando el fallo es `unreachable`. Si se detuvo, no descarga el catálogo.
- [ ] **Step 4:** `startSync` ejecuta `sync` al iniciar, con `online`, cada minuto si hay pendientes o está sin conexión, y cada 5 minutos si la página está visible. Se llama desde `Workspace`. Las pestañas se avisan con `BroadcastChannel("offline")`.
- [ ] **Step 5:** `WEB`. Esperado: todo pasa.
- [ ] **Step 6: Commit** `feat(frontend): queue offline sales and send them in order`.

### Task 6: Cobrar sin red y resolver pendientes

**Files:** crear `PendingSales.tsx`; modificar `SaleRegister.tsx`, `SalesPage.tsx`, `register/config.ts`, `ProductPicker.tsx`, `OpenShiftPanel.tsx`, `CloseShiftFormModal.tsx`, `InventoryApp.tsx`, `StockCountForm.tsx`, `offlineSales.ts`. Prueba: `offline.test.mjs`.

**Consumes:** todo lo producido en las tareas 4 y 5.

**Produces:**

```ts
// offlineSales.ts
export function offlineSaleError(lines: SaleLine[], shift: KnownShift | null, available: ProductListItem[]): string | null;
export function toPendingSale(id: string, lines: SaleLine[], amountReceived: number, shift: KnownShift, user: User, soldAt: Date): PendingSale;
export function blocksLogout(pending: PendingSale[], userId: number): boolean;   // an own sale without error
export function blocksClosing(pending: PendingSale[], shiftId: string): boolean; // any sale of that shift
export function chargeSale(deps: {
  online: () => Promise<RegisteredSale>; offline: boolean; saveOffline: () => Promise<void>;
}): Promise<{ kind: "registered"; sale: RegisteredSale } | { kind: "pending" }>;
// ProductPicker: optional prop search?: (text: string, signal: AbortSignal) => Promise<ProductListItem[]>
```

- [ ] **Step 1: Pruebas que fallan:**
  - `chargeSale`: con respuesta devuelve `registered`; con estado 0 guarda y devuelve `pending`; con 409 no guarda y propaga el error; con `offline` no llama a `online`; si `saveOffline` falla, propaga el error.
  - `offlineSaleError`: sin turno conocido, producto fuera del catálogo local o cantidad mayor que la disponible devuelve un mensaje; si todo alcanza, `null`.
  - `blocksLogout`: propia sin error, verdadero; propia con error o ajena, falso. `blocksClosing`: depende solo del turno.
- [ ] **Step 2:** Ejecutarlas. Esperado: fallan.
- [ ] **Step 3: Cobro.** `SaleRegister` usa `chargeSale` con `withTimeout(registerSale(…), 10_000)` y el `saleId` de la tarea 1. Guardar sin red valida con `offlineSaleError` datos recién leídos de IndexedDB y espera a `addPending`. Al registrar con red llama a `subtractStock`; si esa copia local falla, la venta sigue siendo correcta. Si no se pudo guardar, conserva partidas y UUID, y muestra "No se pudo confirmar ni guardar la venta. No la cobres de nuevo: reintenta con los mismos productos."
- [ ] **Step 4: Búsqueda y turno.** El buscador y el escáner de ventas usan la API y, si falla con `unreachable`, tarda 10 segundos o ya está sin conexión, el catálogo local disponible. El turno hace lo mismo con `getShift`. Cargar el turno en Ventas o Caja lo guarda; cerrarlo guarda `null` de inmediato.
- [ ] **Step 5: Pendientes.** `PendingSales` muestra el aviso del diseño, "Sincronizar ahora", y cada venta con hora, total, vendedor y error. Con ventas de otro usuario indica que debe entrar esa persona o un administrador. "Descartar" aparece solo a un administrador en ventas `rejected`, con `Popconfirm`: "El dinero de esta venta no quedará registrado. ¿Descartarla?".
- [ ] **Step 6: Bloqueos,** con la cola recién leída de IndexedDB. Cerrar caja se comprueba al abrir el formulario y al guardar. Cerrar sesión se comprueba **antes** de `disablePushNotifications`. Ambos explican el motivo y ofrecen sincronizar. El conteo muestra "Sincroniza las ventas pendientes antes de contar." si hay alguna.
- [ ] **Step 7:** `WEB`. Esperado: todo pasa.
- [ ] **Step 8: Prueba en navegador** contra la API local:
  1. Vender sin red, recargar y comprobar que la venta sigue pendiente.
  2. Recuperar la red: recibe folio y las existencias coinciden con el servidor.
  3. Registrar con red y perder solo la respuesta: queda una venta.
  4. Dos pestañas con pendientes: cada venta se registra una vez.
  5. Vender la última pieza en otro dispositivo durante el corte: aparece "Por revisar (-1)".
- [ ] **Step 9: Commit** `feat(frontend): sell without a connection`.

### Task 7: Documentación y comprobación final

**Files:** crear `docs/adr/ADR-028-ventas-sin-conexion.md`; modificar `docs/adr.md`, `ADR-010`, `ADR-019`, `ADR-024`, `ADR-025`, `project-documentation.md`, `IMPLEMENTATION_PLAN.md`, `CURRENT_TASK.md`, `docs/testing/*.md` y los README afectados.

- [ ] **Step 1:** ADR con las decisiones y los riesgos del diseño. Los ADR modificados solo agregan qué parte reemplaza o amplía ADR-028.
- [ ] **Step 2:** Actualizar RN-003 y RN-004 con la excepción, los requisitos de ventas y caja, el modelo de datos y el catálogo de pruebas.
- [ ] **Step 3:** `TEST FullyQualifiedName~Tests` y `WEB`. Esperado: sin fallos nuevos respecto a la preparación.
- [ ] **Step 4: Commit** `docs: record the offline sales`.
- [ ] **Step 5: Pendiente del dueño,** con el despliegue: en Android y en un iPhone con la aplicación instalada, abrir sin red, escanear, vender, cerrar y reabrir, recuperar la red y actualizar a una versión nueva.

**Despliegue:** la base y la API deben publicarse juntas, con la caja sin uso: la API anterior no puede vender con las funciones nuevas. Una pestaña abierta con el frontend anterior recibe `400` al vender hasta recargarla, porque no envía `id`.

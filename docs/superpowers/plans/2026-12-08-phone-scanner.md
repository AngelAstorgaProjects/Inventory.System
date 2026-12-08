# Teléfono como lector de códigos: plan de implementación

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** que los códigos escaneados en el teléfono aparezcan en la venta abierta en la computadora del mismo usuario.

**Architecture:** el teléfono publica cada código con un `POST`. Un singleton de la API lo pasa a la conexión SSE más reciente de ese usuario. `SaleRegister` lee la conexión con `apiFetch` y usa su función `scan` actual.

**Tech Stack:** .NET 10 (`TypedResults.ServerSentEvents`, `Channel<T>`), React, Ant Design y `@zxing/browser`. Sin tablas ni dependencias nuevas.

**Spec:** [docs/superpowers/specs/2026-12-08-phone-scanner-design.md](../specs/2026-12-08-phone-scanner-design.md)

## Global Constraints

- El usuario sale del token, nunca de la petición. Roles: administrador y encargado.
- Código obligatorio, de hasta `Product.BarcodeMaxLength` (50) caracteres.
- Señal de vida cada 15 segundos; el cliente se reconecta tras 45 segundos sin datos.
- Sin reintento automático del `POST`.
- Comentarios del código en inglés; interfaz, errores y documentación en español.
- Commits locales, sin `Co-Authored-By` ni otra atribución. No hacer push.

**Comandos**, desde la raíz en Git Bash:

| Nombre | Comando |
| --- | --- |
| `TEST <filtro>` | `dotnet test Inventory.System.Backend/Inventory.System.Tests --artifacts-path "$TEMP/easysell-artifacts" --filter "<filtro>"` |
| `WEB` | `pnpm --dir Inventory.System.Frontend lint && pnpm --dir Inventory.System.Frontend test && pnpm --dir Inventory.System.Frontend build` |

## Review Focus

1. Un cuadro borroso entre dos lecturas del mismo producto no agrega otra pieza (tarea 3).
2. El token vence con la pantalla abierta: hay una sola reconexión con sesión renovada, no un bucle (tareas 1 y 2).
3. La API se reinicia o no responde: el cliente espera cada vez más y no agota el límite de renovaciones, que es de 5 por minuto (tarea 2).
4. Se pierde la respuesta del `POST`: el teléfono no afirma que falló ni lo repite (tarea 3).
5. Se abre Ventas en otra pestaña y se cierra: la primera vuelve a recibir (tarea 1).

## Archivos

| Capa | Crear | Modificar |
| --- | --- | --- |
| Application | `Interfaces/Services/IScanRelay.cs`, `Services/ScanRelay.cs` | `SaleErrors.cs`, `DependencyInjection.cs` |
| Api | `Streaming/ScanStream.cs` | `SaleContracts.cs`, `SalesController.cs` |
| Pruebas | `Unit/Sales/ScanRelayTests.cs`, `Unit/Sales/ScanStreamTests.cs`, `Integration/Sales/ScansTests.cs`, `tests/scans.test.mjs` | — |
| Frontend | `shared/api/serverEvents.ts`, `features/sales/scan/saleScans.ts`, `features/sales/scan/ScanForSalePage.tsx` | `apiRequest.ts`, `salesApi.ts`, `register/config.ts`, `SaleRegister.tsx`, `BarcodeScanButton.tsx`, `InventoryApp.tsx`, `App.css` |

## Preparación

- [x] Crear `feature/phone-scanner` desde `origin/develop`, que ya incluye las ventas sin conexión.
- [x] Ejecutar `TEST FullyQualifiedName~Sales` y `WEB`. Anotar lo que ya falle.
- [x] Commit: `docs: add the design and the plan of the phone scanner`.

---

### Task 1: API

**Produces:**

- `IScanRelay`, singleton: `ScanListener Listen(int userId)` y `bool Publish(int userId, string barcode)`.
- `ScanListener : IDisposable`, con `ChannelReader<string> Barcodes`. `Dispose` quita la conexión y se puede llamar dos veces.
- `ScanStream.ReadAsync(IScanRelay relay, int userId, TimeSpan lifetime, TimeSpan pingEvery, CancellationToken ct) : IAsyncEnumerable<SseItem<string>>`. Eventos: `ready` al empezar, `scan` con el código en `data` y `ping`.
- `SaleErrors.NoScanListener`: `sale.no_scan_listener`, conflicto, "Ninguna computadora está recibiendo. Abre Ventas en la computadora con tu usuario y un turno de caja abierto."
- `PublishScanRequest([Required, MaxLength(Product.BarcodeMaxLength)] string Barcode)`.
- `GET /api/sales/scans` y `POST /api/sales/scans` (`204`, `400`, `401`, `409`).

- [x] **Step 1: Pruebas que fallan.**

| Prueba | Comprueba |
| --- | --- |
| `Publish_WithoutListener_ReturnsFalse` | `false`, y un oyente posterior no recibe ese código |
| `Publish_ReachesOnlyTheSameUser` | Lo lee el usuario 1; el lector del usuario 2 queda vacío |
| `Publish_ReachesTheNewestListener_AndThePreviousOneWhenItCloses` | Con A y B recibe B; tras `B.Dispose()` recibe A; tras `A.Dispose()` devuelve `false` |
| `Stream_StartsWithReady_AndEndsWhenItsLifetimeEnds` | `lifetime` de 100 ms: primer evento `ready`, termina sin excepción y `Publish` devuelve `false` |
| `Stream_SendsPings_WhileNothingIsScanned` | `pingEvery` de 20 ms: llega `ping` y un código posterior llega como `scan` |
| `Scans_ReachTheListenerOfTheSameUser` (integración) | Con `HttpCompletionOption.ResponseHeadersRead`, esperar `ready`; el `POST` responde `204` y se lee `event: scan` con `data: 7501055300075` |
| `Scans_OfAnotherUser_Return409` (integración) | Un usuario escucha y otro publica: `409` con `sale.no_scan_listener` |
| `Scans_WithoutSession_Return401` (integración) | `GET` y `POST` |
| `Scans_WithAnInvalidBarcode_Return400` (integración) | Vacío, y 51 caracteres |

  Cada lectura de las pruebas tiene un límite de 5 segundos, para que un fallo no las deje colgadas.

- [x] **Step 2:** `TEST FullyQualifiedName~Scan`. Esperado: no compila, porque faltan los tipos.
- [x] **Step 3: `ScanRelay`.** Un `Dictionary<int, List<ScanListener>>` protegido con un `lock`. `Publish` escribe en el último de la lista. La última conexión que se cierra quita también la clave del usuario. Marcar el límite: `// shortcut: listeners live in this process, use LISTEN/NOTIFY when the API has more than one instance`.
- [x] **Step 4: `ScanStream`.** Libera el oyente en un `finally`. Terminar por `lifetime` es un final normal.
- [x] **Step 5: Controlador.**
  - `GET` devuelve `TypedResults.ServerSentEvents`, con `X-Accel-Buffering: no` y `[DisableHttpMetrics]`.
  - `lifetime` llega hasta el claim `exp` **más** el `ClockSkew` de `JwtBearerOptions` y 1 segundo. Si cerrara justo en `exp`, la API aún aceptaría el token viejo durante 30 segundos y el cliente se reconectaría en bucle.
  - El `CancellationToken` combina `RequestAborted` con `IHostApplicationLifetime.ApplicationStopping`, para que una conexión abierta no retrase el apagado.
- [x] **Step 6:** `TEST FullyQualifiedName~Scan` y `TEST FullyQualifiedName~Sales`. Esperado: todo pasa.
- [x] **Step 7: Commit** `feat(api): relay scanned barcodes to the computer of the same user`.

### Control: SSE en Render

Requiere un despliegue autorizado por el dueño. Las tareas 2 a 4 siguen en local sin esperarlo; si Render retiene los eventos, habrá que rehacer la conexión.

- [ ] Con un token del dueño en `$TOKEN`, escuchar a través del **frontend**: `curl -N -H "Authorization: Bearer $TOKEN" https://inventory-system-frontend-fasa.onrender.com/api/sales/scans`. Esperado: `ready` enseguida y un `ping` cada 15 segundos, no varios juntos.
- [ ] Desde otra terminal, publicar un código en la misma URL. Esperado: `204`, y el código aparece en menos de 1 segundo.
- [ ] Cerrar la primera terminal y publicar otra vez enseguida. Esperado: `409`. Si responde `204`, el proxy no avisa a la API que la pantalla se cerró.
- [ ] Si los eventos se retienen, detener el plan y volver al diseño con el enfoque B.

### Task 2: La computadora recibe los códigos

**Consumes:** `GET /api/sales/scans` y sus eventos `ready`, `scan` y `ping`.

**Produces:**

- `apiStream(path: string, signal: AbortSignal): Promise<ReadableStream<Uint8Array>>` en `apiRequest.ts`, sobre `sendRequest`.
- `readServerEvents(body: ReadableStream<Uint8Array>): AsyncGenerator<{ event: string; data: string }>` en `serverEvents.ts`.
- `listenToScans(onScan: (barcode: string) => void, signal: AbortSignal, times?: { retryMs: number; maxRetryMs: number; silenceMs: number }): Promise<void>` en `saleScans.ts`. Valores: 1,000, 30,000 y 45,000.
- `saleText.scanWhileCharging`: "Llegó un código mientras se cobraba y no se agregó. Escanéalo de nuevo en la siguiente venta."
- `saleText.scanWhileUnconfirmed`: "Llegó un código, pero esta venta espera confirmación y no se agregó."

- [x] **Step 1: Pruebas que fallan** en `scans.test.mjs`, con `fetch` simulado y tiempos de milisegundos:

| Prueba | Comprueba |
| --- | --- |
| `an event split in several chunks is read once` | `event: scan\ndata: 750\n\n` partido byte por byte da un evento; también con `\r\n` |
| `only scan events reach the sale` | `ready`, `ping` y `scan` llaman a `onScan` una vez |
| `a closed connection opens again` | Dos respuestas seguidas; llegan los códigos de ambas |
| `a silent connection is cancelled and opened again` | Un cuerpo que nunca envía se cancela al pasar `silenceMs` |
| `failures wait longer each time and ready resets the wait` | Esperas 1×, 2×, 4× hasta `maxRetryMs`; después de `ready`, 1× |
| `an expired token is renewed once` | `401`, renovación y conexión con el token nuevo: una sola llamada a `/api/auth/refresh` |
| `a lost session or a leaving screen stops listening` | Tras un `401` definitivo, un `403` o `abort`, la promesa termina y no hay más llamadas |

- [x] **Step 2:** `pnpm --dir Inventory.System.Frontend test`. Esperado: fallan por módulos inexistentes.
- [x] **Step 3: Implementar** los tres módulos. `listenToScans` no llama a `reportUnreachable`: un fallo aquí no pone la aplicación sin conexión.
- [x] **Step 4: `SaleRegister`.** Un efecto que depende solo de `shift === "open"` llama a `listenToScans` y aborta al desmontar. El código pasa por `useEffectEvent`, para ver el estado actual sin reconectar en cada cambio: con `saving` o `unanswered` muestra el aviso correspondiente; si no, llama a `scan`.
- [x] **Step 5:** `WEB`. Esperado: todo pasa.
- [x] **Step 6: Comprobar en local.** Con Ventas abierta, publicar un código real con `curl`: aparece en la venta. Repetirlo suma una pieza. Un código inexistente muestra el aviso actual.
- [x] **Step 7: Commit** `feat(frontend): add the barcodes scanned on the phone to the sale`.

### Task 3: Pantalla del teléfono

**Consumes:** `POST /api/sales/scans` y `sale.no_scan_listener`.

**Produces:**

- `publishScan(barcode: string): Promise<void>` en `salesApi.ts`.
- `createScanFilter(quietMs = 1000): (barcode: string, now: number) => boolean` en `saleScans.ts`. Guarda cuándo vio por última vez **cada** código, y cada lectura reinicia su espera.
- `scanErrorText(error: unknown): string` en `saleScans.ts`. Si `unreachable(error)`: "No se sabe si llegó. Revisa la venta en la computadora antes de escanearlo otra vez." Si no, `errorText(error)`.
- `CameraReader`, exportado desde `BarcodeScanButton.tsx`, con `continuous?: boolean`.
- `ScanForSalePage`, en la ruta `/escanear`.

- [x] **Step 1: Pruebas que fallan** en `scans.test.mjs`:

```js
test('a barcode counts again only after it leaves the camera', () => {
  const isNew = createScanFilter(1000)
  assert.equal(isNew('750', 0), true)
  assert.equal(isNew('750', 800), false)
  // The wait starts again with each read
  assert.equal(isNew('750', 1700), false)
  assert.equal(isNew('750', 2700), true)
})

test('two barcodes in view do not count again and again', () => {
  const isNew = createScanFilter(1000)
  assert.deepEqual([isNew('750', 0), isNew('751', 200), isNew('750', 400), isNew('751', 600)], [true, true, false, false])
})
```

  También: `publishScan` envía `{"barcode":"750"}` una sola vez aunque falle la red, y `scanErrorText` distingue el estado `0` del `409`.

- [x] **Step 2:** `pnpm --dir Inventory.System.Frontend test`. Esperado: fallan las nuevas.
- [x] **Step 3: `CameraReader`.** Con `continuous` no se detiene tras leer y usa 200 ms en `delayBetweenScanAttempts` y `delayBetweenScanSuccess`: con los 500 ms por defecto, dos cuadros borrosos bastarían para contar otra pieza. Sin `continuous`, todo queda igual.
- [x] **Step 4: `ScanForSalePage`.** `PageHeading` "Escanear para venta", con subtítulo "Abre Ventas en la computadora con tu mismo usuario. Para agregar otra pieza, retira el código y vuelve a mostrarlo." Debajo, la cámara y los últimos 10 códigos, el más reciente primero, en una lista con `aria-live="polite"`. Cada uno dice "Enviando", "Enviado" o el texto de `scanErrorText`. El envío usa `withTimeout(publishScan(code), answerTimeoutMs)`.
- [x] **Step 5: Menú.** Agregar `{ key: "escanear", label: "Escanear para venta", icon: <BarcodeOutlined />, className: "mobile-only" }` **después de `caja`**, para no mover los tres accesos de la barra inferior. En `App.css`: `.sidebar .mobile-only { display: none; }`, con la especificidad necesaria para ganar a Ant Design.
- [x] **Step 6:** `WEB`. Esperado: todo pasa.
- [x] **Step 7: Comprobar en el navegador,** a 390 px y en escritorio: la entrada aparece solo en el menú móvil, la barra inferior no cambia y los demás botones de escanear siguen cerrando la cámara tras leer.
- [x] **Step 8: Commit** `feat(frontend): scan products for a sale from the phone`.

### Task 4: Documentación y cierre

**Files:** crear `docs/adr/ADR-029-telefono-como-lector-con-sse.md`; modificar `docs/adr.md`, `ADR-019`, `project-documentation.md` (requerimiento de ventas y tabla de ADR), `CURRENT_TASK.md`, `IMPLEMENTATION_PLAN.md`, `docs/testing/*.md` y el README del frontend.

- [x] **Step 1:** ADR con los enfoques, la decisión y los límites conocidos del diseño. `ADR-019` solo agrega que ADR-029 permite leer de forma continua.
- [x] **Step 2:** `TEST FullyQualifiedName~Tests` y `WEB`. Esperado: todo pasa, salvo lo anotado en la preparación.
- [x] **Step 3: Commit** `docs: record the phone scanner`.
- [ ] **Step 4: Pendiente del dueño,** con el despliegue, en un Android y un iPhone:
  1. Escanear varios productos, repetir uno y cobrar en la computadora.
  2. Dejar un código quieto frente a la cámara: se agrega una sola vez. Si no, ajustar `quietMs`.
  3. Cerrar Ventas y escanear: el teléfono avisa.
  4. Bloquear y desbloquear el teléfono: la cámara vuelve a leer.
  5. Dejar Ventas abierta más de 16 minutos y escanear: el código llega.

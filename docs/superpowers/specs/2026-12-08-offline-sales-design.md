# Ventas sin conexión

**Estado:** aprobado el 2026-12-08. Se implementó con las correcciones hechas al preparar el plan (ver el final), que se informaron al dueño y no tuvo objeciones.

## Objetivo

Que el encargado pueda seguir cobrando en efectivo cuando se cae la red, y que esas ventas lleguen al servidor sin perderse ni duplicarse.

Principio: **una venta cobrada sin conexión no se rechaza por cambios que el dispositivo no podía conocer.** El dinero ya está en la caja. Se registra y se marca lo que un administrador deba revisar.

## Alcance

Incluye:

- Abrir la aplicación, buscar o escanear productos y cobrar sin red, en un turno que el dispositivo ya vio abierto.
- Enviar las ventas pendientes al volver la red.
- Existencias negativas, solo como resultado de ventas sin conexión.

Queda fuera:

- Abrir o cerrar caja, iniciar sesión, y registrar entradas, ajustes o conteos sin red.
- Enviar ventas con la aplicación cerrada (Background Sync no existe en iPhone).
- Compartir ventas pendientes entre dispositivos.

No debe pasar:

- Que una venta pendiente se borre sin que el servidor la confirme o un administrador la descarte.
- Que una venta con red pueda dejar existencias negativas.
- Que la aplicación siga mostrando una versión vieja cuando hay red.

## Enfoques considerados

### Falta de existencias al sincronizar

| Enfoque | A favor | En contra |
| --- | --- | --- |
| **A. Permitir negativos (elegido por el dueño)** | El saldo se corrige solo al capturar la entrada que faltaba. El movimiento coincide con la venta. | Cambia RN-003 y RN-004. `products` pierde la restricción de la base. |
| B. Dejar en 0 y anotar el faltante | Nunca hay negativos. | Una entrada posterior deja piezas de más. |
| C. Retener la venta | Casi no cambia el inventario. | La venta no aparece y el arqueo no cuadra. |

### API (propuesto)

| Enfoque | A favor | En contra |
| --- | --- | --- |
| **Endpoint propio, `POST /api/sales/offline`** | Las reglas flexibles no tocan las de la venta con red. | Un contrato más. |
| Campos opcionales en `POST /api/sales` | Un solo contrato. | Un error al combinar campos relajaría la venta con red. |

### Archivos de la aplicación (propuesto)

| Enfoque | A favor | En contra |
| --- | --- | --- |
| **Ampliar `public/sw.js` a mano** | Conserva las notificaciones y no agrega dependencias. | La compilación debe generar la lista de archivos. |
| `vite-plugin-pwa` | Genera la lista y maneja la caché. | Dependencia nueva para poco código. |

## Decisiones acordadas

- **Catálogo local:** `id`, existencias, nombre, código de barras y precio de cada producto activo.
- **Sin red también se validan las existencias** con los datos locales, descontando las ventas pendientes.
- **Al servidor se envía la cantidad**, nunca las existencias resultantes.
- **Orden al volver la red:** primero se envían las ventas y después se descarga el catálogo.
- **Duplicados:** el dispositivo genera el UUID de la venta, con o sin red.
- **Precio cambiado o producto inactivo:** se acepta con el precio cobrado y se marca.
- **Turno ya cerrado desde otro dispositivo:** la venta entra en su turno original, marcada como tardía. El efectivo contado no cambia; el esperado y la diferencia se recalculan (corrección 1).
- **Con ventas pendientes** no se puede cerrar caja ni sesión desde ese dispositivo, con los límites de la corrección 2.

## Diseño

### Dispositivo

**Service worker.** Se registra para todos los usuarios al iniciar, ya no solo al activar notificaciones. Al instalarse guarda los archivos de la compilación, incluido el lector de códigos que se carga bajo demanda. Las páginas se piden primero a la red y usan la copia si falla o tarda; los archivos con hash salen de la copia. `/api` nunca pasa por la caché.

**IndexedDB**, sin dependencias, con tres almacenes:

| Almacén | Contenido |
| --- | --- |
| `products` | Catálogo local |
| `pendingSales` | UUID, usuario, turno, hora, productos con nombre, cantidad y precio, importe recibido, y último error |
| `state` | Último usuario, último contacto con el servidor, turno abierto conocido y hora del catálogo |

La aplicación pide almacenamiento persistente con `navigator.storage.persist()`.

**Existencias disponibles** = catálogo − ventas pendientes. Al confirmarse una venta, la misma transacción de IndexedDB la quita de la cola y resta sus cantidades del catálogo, para que no reaparezcan piezas.

**Catálogo.** Se descarga con el listado actual de productos, en páginas de 100, al abrir la aplicación, al volver la red y cada 5 minutos con la aplicación visible. Solo se reemplaza cuando llegaron todas las páginas.

**Sesión.** Si la renovación falla por falta de red, se usa el último usuario durante 12 horas desde el último contacto con el servidor, lo mismo que dura la sesión. No se guardan tokens ni contraseñas. Un `401` sigue llevando al login y conserva la cola.

**Cobro:**

1. La venta recibe su UUID al confirmar y se intenta con red.
2. Si no hay respuesta en 10 segundos, o responde `502`, `503` o `504`, se guarda como pendiente **con el mismo UUID**. Si el servidor sí la había registrado, el reenvío devuelve la original.
3. Antes de guardarla se validan el turno conocido y las existencias locales. Si no pasa, se avisa que no se pudo confirmar, y la venta en pantalla conserva su UUID para reintentar.
4. Solo se muestra como cobrada cuando IndexedDB confirma que la guardó.

Los demás errores con red se comportan como hoy.

**Envío.** Ocurre al abrir la aplicación, con el evento `online`, cada minuto si hay pendientes y con el botón "Sincronizar ahora". Envía una por una, en orden. `navigator.locks` impide que dos pestañas envíen a la vez.

- Sin respuesta, `401`, `408`, `429`, `502`, `503` o `504`: se detiene y reintenta después.
- Otro error: lo guarda, deja la venta en la cola y sigue con las demás (corrección 3).

**De quién es la venta.** El dispositivo solo envía las del usuario que inició sesión. Un administrador puede enviar las de otro usuario, por si fue desactivado; la venta conserva a su vendedor. Solo un administrador puede descartar una venta, con confirmación, y solo si el servidor ya la rechazó.

**Pantalla de ventas:**

```text
┌──────────────────────────────────────────────────────┐
│ Sin conexión · existencias de las 10:42              │
│ 2 ventas pendientes · $184.50   [Sincronizar ahora]  │
└──────────────────────────────────────────────────────┘
  Venta guardada en este dispositivo
  Pendiente de sincronizar · Cambio a entregar $15.50
```

El folio aparece al sincronizar. La lista de pendientes muestra hora, total, vendedor y error. Al cerrar caja o sesión con pendientes, se explica por qué no se puede y se ofrece sincronizar. Las demás páginas muestran el error de conexión actual.

### API

`POST /api/sales` recibe además el `id`. Sus reglas no cambian.

`POST /api/sales/offline` recibe `id`, `cashShiftId`, `sellerUserId`, `soldAt`, `amountReceived` e `items` (`productId`, `quantity`, `unitPrice`). Pasos, en una transacción:

1. Bloquea el turno indicado, abierto o cerrado, y después los productos en orden de `id` (ADR-024).
2. Si el `id` ya existe con el mismo vendedor, total y productos, devuelve la venta original. Si los datos no coinciden, responde `409`.
3. Calcula el total con los precios recibidos y comprueba que el importe lo cubra.
4. Guarda la venta, las partidas y los movimientos, aunque las existencias queden negativas.

`POST /api/sales` hace la misma comprobación del paso 2 antes de exigir que el turno siga abierto: un reintento no debe fallar porque el turno se cerró después.

Se rechazan los datos inválidos, un turno o producto inexistente, y un `sellerUserId` distinto del usuario actual si este no es administrador.

**Hora.** Si `soldAt` es anterior a la apertura, posterior al cierre o futura, se ajusta al límite más cercano y la venta se marca. No se rechaza por un reloj incorrecto.

**Avisos.** "Producto agotado" se envía cuando una venta lleva las existencias de más de 0 a 0 o menos.

### Base de datos

- `sales`: `synced_at` (nulo en ventas con red), `has_inactive_product` y `sold_at_adjusted`. `created_at` guarda la hora de la venta.
- `sale_items`: `catalog_price`, el precio del servidor al sincronizar (nulo en ventas con red). Si difiere de `price`, la venta se muestra con precio distinto.
- La marca de tardía no se guarda: se deriva de `synced_at` y la hora del cierre.
- `products`: se quita `stock_quantity >= 0`.
- `stock_movements`: se permite `previous_stock` negativo; `new_stock` negativo solo en ventas y entradas.
- `stock_count_items`: se permite `expected_stock` negativo; `counted_stock` no cambia.
- `create_sale` y `create_sale_item` cambian de parámetros. Hay que borrar la firma anterior, porque `CREATE OR REPLACE` crearía otra función.

`stock_movements.created_at` sigue siendo la hora del servidor. Así el historial conserva el orden de los saldos, y una venta tardía entra en el siguiente reporte de movimientos en lugar de faltar en uno ya enviado.

### Cambios visibles en otras pantallas

- Existencias negativas: "Por revisar (-2)" en productos y en el panel de inicio.
- Conteo: no se pueden copiar como contadas unas existencias negativas.
- Historial y detalle de ventas: marcas "Sin conexión", "Tardía", "Precio distinto", "Producto inactivo" y "Hora ajustada".
- Detalle de un turno cerrado: número y total de ventas tardías, para explicar por qué cambió la diferencia del arqueo.

## Riesgos aceptados

- **Pérdida del dispositivo:** si se borran los datos del navegador o se pierde el equipo antes de sincronizar, esas ventas se pierden.
- **Precio enviado por el dispositivo:** un encargado podría manipular la petición y registrar otro precio. No se puede impedir sin rechazar ventas cobradas; queda visible con `catalog_price` y la marca.
- **Conteo con ventas pendientes:** si se cuenta y resuelve una diferencia antes de sincronizar, la venta se descuenta dos veces. Hay que sincronizar antes de contar; la pantalla lo avisa solo en el dispositivo que tiene pendientes.
- **Cierre desde otro dispositivo:** el servidor no sabe que hay pendientes en otro equipo.
- **Datos en el dispositivo:** el catálogo, el nombre del usuario y las ventas pendientes quedan legibles para quien use ese navegador.

## Pruebas

- **Backend, unitarias:** negativos permitidos solo donde toca, ajuste de la hora y total con precios recibidos.
- **Backend, integración:**
  - Reenvío con el mismo `id`, también simultáneo y después del cierre, y `409` con datos distintos.
  - Precio cambiado, producto inactivo y turno cerrado.
  - Negativo corregido con una entrada y con un ajuste.
  - Conteo con existencias negativas.
  - Vendedor ajeno, con encargado y con administrador.
  - **La venta con red sin existencias se sigue rechazando.** La base ya no lo impide.
- **Frontend:** existencias disponibles, clasificación de errores, orden del envío, y cola intacta tras un fallo.
- **Manual, en Android y iPhone:** abrir sin red, escanear, vender, cerrar y reabrir la aplicación, recuperar la red, y actualizar a una versión nueva.

## Orden de entrega

1. UUID en la venta con red. Corrige por sí solo el riesgo actual de duplicar una venta al reintentar.
2. Base de datos y API de ventas sin conexión, con existencias negativas y sus pantallas.
3. Service worker, sesión y catálogo local.
4. Cola, envío y pantalla de pendientes.

## Documentación

- Actualizar RN-003, RN-004, los requisitos de ventas y los documentos de pruebas.
- ADR nuevo, que reemplaza en parte ADR-019 y ADR-025 (nada en caché) y ADR-024 (precio y turno de la venta), y amplía ADR-010 (sesión).

## Queda a criterio de quien lo implemente

Nombres de archivos y componentes, cómo genera la compilación la lista de archivos, la espera antes de usar la copia de una página, y los textos exactos.

Una venta pendiente puede enviarse después de actualizar la aplicación o la API, así que los cambios futuros a `POST /api/sales/offline` y a IndexedDB deben aceptar las ventas ya guardadas.

## Correcciones al preparar el plan

1. **Arqueo:** el sistema solo guarda el efectivo contado; el esperado y la diferencia se calculan al consultar. Una venta tardía los cambia. Es lo correcto, porque su dinero ya estaba en la caja al contar: un sobrante de $10.00 pasa a cuadrar. El turno muestra el total de ventas tardías, con el que se puede obtener la diferencia original.
2. **Bloqueos:** bloquear siempre dejaría el dispositivo sin salida, porque nadie más podría entrar a resolver la venta. Cerrar sesión se bloquea solo con ventas propias que aún no tienen error. Cerrar caja se bloquea con cualquier venta pendiente de ese turno.
3. **Error `500`:** no detiene la cola, para que una venta con problemas no retenga a las demás. Se reintenta y no se puede descartar.

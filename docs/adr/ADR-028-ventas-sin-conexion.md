# ADR-028: Ventas sin conexión con cola en el dispositivo y existencias negativas

* **Estado:** Accepted
* **Fecha:** 2026-12-08
* **Autores:** Equipo del proyecto
* **Modifica:** [ADR-019](ADR-019-app-instalable-y-lectura-con-camara.md) y [ADR-025](ADR-025-notificaciones-push-de-productos-agotados.md) (los archivos de la aplicación se guardan en caché), [ADR-024](ADR-024-venta-en-una-transaccion-y-folio-con-secuencia.md) (precio, turno y existencias de la venta sin conexión) y [ADR-010](ADR-010-sesion-en-el-frontend.md) (entrar sin conexión)

## Contexto

Si se cae la red, la tienda no puede cobrar. Una venta cobrada sin conexión ya tiene su dinero en la caja, así que no debe rechazarse por cambios que el dispositivo no podía conocer. Abrir y cerrar caja, iniciar sesión y mover inventario siguen necesitando conexión.

## Opciones consideradas

* **Si faltan existencias al sincronizar:**
  * Permitir negativos: el saldo se corrige al capturar la entrada que faltaba.
  * Dejar en 0 y anotar el faltante: una entrada posterior deja piezas de más.
  * Retener la venta: no aparece y el arqueo no cuadra.
* **API:** un endpoint propio, o campos opcionales en `POST /api/sales`. Con los campos opcionales, un error al combinarlos relajaría la venta con conexión.
* **Archivos de la aplicación:** ampliar `public/sw.js` a mano, o `vite-plugin-pwa`, que agrega una dependencia para poco código.

## Decisión

Se permiten existencias negativas, con un endpoint propio y el `sw.js` escrito a mano.

### Servidor

* El dispositivo genera el UUID de toda venta, con o sin conexión. Repetir un `id` con los mismos datos devuelve la venta original; con datos distintos responde `409` (`sale.id_already_used`).
* `POST /api/sales/offline` registra la venta en su turno original, abierto o cerrado, con el precio cobrado y aunque falten existencias o el producto esté inactivo. Conserva el orden de bloqueos de ADR-024.
* Una hora anterior a la apertura, posterior al cierre o futura se ajusta al límite más cercano. El movimiento de inventario lleva la hora del servidor.
* La venta muestra lo que hay que revisar: sin conexión, tardía, precio distinto, producto inactivo y hora ajustada.
* Un encargado solo envía sus ventas. Un administrador puede enviar las de otro usuario, y la venta conserva a su vendedor.
* `POST /api/sales` sigue rechazando la venta sin existencias. Ahora solo lo impide la API, porque la base ya permite negativos.

### Dispositivo

* El *service worker* guarda los archivos de la compilación. Las páginas se piden primero a la red, y `/api` nunca pasa por la caché.
* IndexedDB guarda el catálogo activo, las ventas pendientes, el último usuario y el turno abierto. No guarda tokens ni contraseñas.
* Sin conexión, el último usuario puede trabajar durante 12 horas desde el último contacto con el servidor.
* Si la venta no recibe respuesta en 10 segundos, o recibe `502`, `503` o `504`, se guarda con el mismo UUID. Antes se validan el turno conocido y las existencias locales menos las ventas pendientes.
* Si tampoco se pudo guardar, el servidor podría tener la venta. Sus productos no se pueden cambiar hasta que responda, y cada reintento le pregunta primero a él.
* Al volver la conexión se envían las ventas una por una y después se descarga el catálogo. Una venta sale de la cola solo si el servidor la confirma, o si un administrador la descarta después de un rechazo definitivo.
* Con ventas pendientes de un turno no se puede cerrar ese turno desde el dispositivo. Cerrar sesión se impide solo con ventas propias sin error, para que otra persona pueda entrar a resolver las demás.

## Consecuencias

* Una venta tardía cambia el efectivo esperado y la diferencia de un turno cerrado, porque se calculan al consultar. El efectivo contado no cambia. El turno muestra el número y el total de ventas tardías.
* Si se borran los datos del navegador o se pierde el equipo antes de sincronizar, esas ventas se pierden.
* Un encargado podría manipular la petición y enviar otro precio. Queda visible al compararlo con `catalog_price`.
* El servidor no sabe si otro dispositivo tiene ventas pendientes. Si se cierra la caja desde otro equipo, llegarán como tardías. Si se cuenta y se resuelve una diferencia antes de sincronizar, la venta se descuenta dos veces.
* El catálogo, el nombre del usuario y las ventas pendientes quedan legibles para quien use ese navegador.
* Las ventas solo se envían con la aplicación abierta, porque iPhone no tiene Background Sync.
* Los cambios futuros a `POST /api/sales/offline` y a IndexedDB deben aceptar las ventas ya guardadas en los dispositivos.
* **Despliegue:** la base y la API se publican juntas y con la caja sin uso, porque la API anterior no puede vender con las funciones nuevas. Una pestaña con el frontend anterior recibe `400` al vender hasta que se recarga.

## Referencias

* [RN-003](../project-documentation.md#rn-003-----existencias-no-negativas) y [RN-004](../project-documentation.md#rn-004-----disponibilidad-para-venta)
* [RF-017](../project-documentation.md#rf-017-----registrar-venta)

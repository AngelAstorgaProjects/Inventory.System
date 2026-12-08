# ADR-024: Venta en una transacción con bloqueo del turno y de los productos, y folio con secuencia

* **Estado:** Accepted
* **Fecha:** 2026-12-04
* **Autores:** Equipo del proyecto
* **Modificado por:** [ADR-028](ADR-028-ventas-sin-conexion.md) (precio, turno y existencias de la venta sin conexión; el `id` lo genera el dispositivo)

## Contexto

Registrar una venta guarda la venta, sus partidas, el cambio de existencias de cada producto y su movimiento (RNF-004). Toca dos recursos que otras operaciones bloquean: el turno abierto, que el cierre bloquea para calcular el esperado ([ADR-023](ADR-023-turno-de-caja-unico-y-bloqueo-del-turno.md)), y las filas de los productos, que entradas y ajustes bloquean para encadenar sus movimientos ([ADR-022](ADR-022-cambios-de-existencias-con-bloqueo-de-fila.md)). Si dos operaciones toman esos bloqueos en distinto orden, pueden esperarse en ciclo.

Además, cada venta necesita un folio único y legible (`sales.sale_number`, `UNIQUE`).

## Opciones consideradas

* **Bloquear primero los productos y después el turno:** una venta podría esperar al turno con productos bloqueados, y retrasar entradas y ajustes mientras se cierra la caja.
* **Folio calculado como el máximo más uno:** dos ventas simultáneas leen el mismo máximo; habría que bloquear la tabla o reintentar ante `23505`.
* **Folio con el id (UUID):** único, pero no se puede dictar ni buscar con comodidad.
* **Bloquear el turno y después los productos en orden de `id`, y folio con una secuencia de PostgreSQL.**

## Decisión

* El servicio abre la transacción con `IUnitOfWork.ExecuteInTransactionAsync`. Busca el turno abierto (`get_open_cash_shift`), lo bloquea (`lock_cash_shift`) y comprueba que siga abierto, porque pudo cerrarse mientras esperaba. Sin turno abierto responde `409` (`cash.no_open_shift`).
* Después bloquea los productos con `lock_products_stock`, en orden de `id`, que devuelve también nombre y precio. El precio cobrado es el de la fila bloqueada, nunca uno enviado por el cliente.
* Con todo bloqueado valida (productos existentes y activos, existencias suficientes, total igual al que mostró la pantalla, importe recibido que cubre el total) y construye `Sale` y sus `SaleItem` antes de la primera escritura. Si algo falla, la transacción se confirma vacía y solo libera los bloqueos.
* Luego guarda la venta (`create_sale`), sus partidas (`create_sale_item`) y, por cada producto, `update_product_stock` y `create_stock_movement` con el id de la venta y tipo venta. Cualquier excepción revierte todo.
* El folio lo genera `create_sale` con la secuencia `sale_number_seq` y el formato `V-00000001`. Una venta revertida consume su número: puede haber saltos y los folios no se reutilizan.
* La fecha de la venta es `clock_timestamp()`, tomada después de los bloqueos, como en ADR-022.

## Consecuencias

* El orden global de bloqueos es: turno y después productos en orden de `id`. El cierre solo bloquea el turno, y entradas y ajustes solo productos, así que ninguna combinación espera en ciclo. Una operación nueva que necesite ambos debe seguir el mismo orden.
* Las ventas de la tienda se registran una tras otra, porque todas bloquean el mismo turno. Con una sola caja no es una limitación.
* Una venta que llega mientras se cierra el turno espera al cierre y recibe `409`, o entra antes y el cierre la cuenta.
* Los folios son únicos sin reintentos, pero no consecutivos si alguna venta se revierte.

## Referencias

* [ADR-022](ADR-022-cambios-de-existencias-con-bloqueo-de-fila.md)
* [ADR-023](ADR-023-turno-de-caja-unico-y-bloqueo-del-turno.md)
* [RNF-004](../project-documentation.md#rnf-004-----atomicidad-de-operaciones-críticas)
* [RNF-005](../project-documentation.md#rnf-005-----consistencia-ante-concurrencia)

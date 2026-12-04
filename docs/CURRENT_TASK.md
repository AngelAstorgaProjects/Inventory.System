# Implementar ventas de punta a punta

## Objetivo y alcance

Implementar las ventas de punta a punta ([RF-017](project-documentation.md#rf-017-----registrar-venta), [RF-018](project-documentation.md#rf-018-----consultar-historial-de-ventas), [RF-019](project-documentation.md#rf-019-----consultar-detalle-de-venta), [RN-004](project-documentation.md#rn-004-----disponibilidad-para-venta) a [RN-008](project-documentation.md#rn-008-----turno-de-caja-obligatorio-para-vender), [RNF-004](project-documentation.md#rnf-004-----atomicidad-de-operaciones-críticas) y [RNF-005](project-documentation.md#rnf-005-----consistencia-ante-concurrencia)): registrar una venta en efectivo en el turno abierto, descontar existencias con sus movimientos, y consultar el historial y el detalle de ventas. Incluye funciones de PostgreSQL, API y pantalla conectada a la API, con pruebas unitarias y de integración.

Es el paso 6 del [plan de implementación](IMPLEMENTATION_PLAN.md). Cierra lo que Inventario y Caja dejaron pendiente: los movimientos de tipo venta (`2`), el enlace del movimiento a su venta, y el corte y el cierre de caja verificados con ventas reales.

Se siguen **estrictamente** los patrones que dejaron productos, usuarios, inventario y caja, tanto en el código como en los ADR. Si algo no encaja en esos patrones, se discute antes de inventar uno nuevo.

Quedan fuera:

- Cancelar, editar o eliminar ventas ([RN-007](project-documentation.md#rn-007-----ventas-definitivas)). Una venta es definitiva.
- Métodos de pago distintos de efectivo. La base solo admite `payment_method = 0`.
- Descuentos, impuestos desglosados y precios distintos al precio del producto.
- Imprimir tickets.
- Conectar Inicio, Discrepancias y Reportes a la API; siguen con datos ficticios.

## Punto de partida

| Presente en el repositorio | Pendiente |
| --- | --- |
| Tabla `sales` con usuario, folio (`sale_number`, `UNIQUE`), método de pago, total, importe recibido y cambio (con `CHECK` de que el recibido cubre el total y de que el cambio es la resta), fecha y turno obligatorio. `sale_items` con producto, cantidad (`> 0`) y precio aplicado. `stock_movements.sale_id` y tipo `2`. `lock_products_stock`, `update_product_stock` y `create_stock_movement` ([ADR-022](adr/ADR-022-cambios-de-existencias-con-bloqueo-de-fila.md)). `get_open_cash_shift` y `lock_cash_shift` ([ADR-023](adr/ADR-023-turno-de-caja-unico-y-bloqueo-del-turno.md)). `ProductPicker` y `BarcodeScanner` en el frontend. | No hay generador de folios, funciones SQL de ventas, endpoints ni pruebas de ventas. `lock_products_stock` no devuelve el precio. `StockMovement` no tiene venta de origen y el repositorio envía `sale_id = NULL`. La pantalla de ventas es de la demo (datos en `localStorage`, caja ficticia) y usa `shared/ui.tsx`. |

## Patrones que se siguen

| Tema | Referencia |
| --- | --- |
| Paginación, búsqueda, filtros y orden en una función SQL, con enum de orden en la API | [ADR-014](adr/ADR-014-paginacion-busqueda-y-orden-en-la-base.md) |
| Unicidad detectada por `UNIQUE`; el repositorio atrapa solo `23505` | [ADR-015](adr/ADR-015-unicidad-con-restricciones-de-la-base.md) |
| Entidad que protege sus reglas, comando de Application, contratos con las constantes de la entidad y `JsonRequired` | [ADR-017](adr/ADR-017-entidades-con-invariantes-y-contratos.md) |
| `apiRequest`, `usePaginatedList`, `AppRecordViewer` con tarjetas, `AppFormModal`, `AppDetailModal` y un `config` por vista | [ADR-018](adr/ADR-018-llamadas-a-la-api-y-plantilla-de-listas.md) |
| Pruebas del frontend con el runner de Node, en CI | [ADR-020](adr/ADR-020-pruebas-del-frontend-en-ci.md) |
| Enums por nombre en el JSON | [ADR-021](adr/ADR-021-enums-por-nombre-en-json.md) |
| Cambios de existencias en una transacción con bloqueo de fila | [ADR-022](adr/ADR-022-cambios-de-existencias-con-bloqueo-de-fila.md) |
| Turno único y bloqueo del turno; Ventas bloquea el turno antes de guardar | [ADR-023](adr/ADR-023-turno-de-caja-unico-y-bloqueo-del-turno.md) |
| Autorización por rol en la API; el frontend solo oculta | [ADR-002](adr/ADR-002-autorizacion-mediante-claims.md) |
| Validación por capas y restricciones en la base | [ADR-003](adr/ADR-003-validacion-por-capas-y-restricciones-bd.md) |

## Decisiones de diseño para esta tarea

- **Capas:** se sigue la secuencia del [plan de implementación](IMPLEMENTATION_PLAN.md): PostgreSQL, backend y frontend.
- **Permisos:** registrar una venta lo hacen el administrador y el encargado, en el turno abierto aunque lo haya abierto otro usuario (la tienda tiene una caja). El historial y el detalle de ventas son solo para el administrador (`403` para el encargado).
- **Turno:** el cliente no envía el turno. Dentro de la transacción, el servicio busca el turno abierto (`get_open_cash_shift`), lo bloquea (`lock_cash_shift`) y vuelve a comprobar que siga abierto, porque pudo cerrarse mientras esperaba el bloqueo. Sin turno abierto responde `409` con `cash.no_open_shift`. Así una venta nunca entra en un turno cerrado y el esperado del cierre incluye todas las ventas del turno ([ADR-023](adr/ADR-023-turno-de-caja-unico-y-bloqueo-del-turno.md)).
- **Orden de los bloqueos:** primero el turno y después los productos en orden de `id`. El cierre solo bloquea el turno, y entradas y ajustes solo bloquean productos, así que ninguna combinación espera en ciclo. Se registra en el ADR nuevo.
- **Una transacción:** con todo bloqueado, el servicio valida (productos existentes y activos, existencias suficientes) y construye las entidades antes de la primera escritura. Luego guarda la venta, sus partidas y, por cada producto, `update_product_stock` y `create_stock_movement` con el id de la venta y tipo `Sale`. Si cualquier paso falla, la excepción revierte todo ([RNF-004](project-documentation.md#rnf-004-----atomicidad-de-operaciones-críticas)). Se reutilizan las funciones de [ADR-022](adr/ADR-022-cambios-de-existencias-con-bloqueo-de-fila.md).
- **Precio:** el precio aplicado es el `unit_price` del producto leído con su fila bloqueada, no un precio enviado por el cliente. `lock_products_stock` pasa a devolver también `unit_price`; como cambia su tipo de retorno, el script repetible hace `DROP FUNCTION` antes de crearla, e Inventario se ajusta al nuevo resultado.
- **Total esperado:** el cliente envía el total que mostró al cobrar. Si el total calculado con los precios actuales es distinto (un precio cambió mientras se armaba la venta), la API responde `409` con un código propio y no guarda nada; la pantalla recarga los precios y pide confirmar de nuevo. Así no se cobra un importe distinto del que se le dijo al cliente.
- **Partidas:** de 1 a 100 productos por venta (cada uno bloquea una fila, como una entrada), cantidad de 1 a 9,999,999, y sin productos repetidos (la API responde `400`; la pantalla suma una unidad a la partida existente). La tabla permite repetidos, pero una partida por producto encadena un solo movimiento por producto.
- **Importes:** total, recibido y cambio como `decimal` en el backend y `NUMERIC(10, 2)` en la base. El total no puede pasar de $99,999,999.99. El importe recibido es obligatorio (`JsonRequired`), tiene dos decimales como máximo y debe cubrir el total; si no, la API responde `409` con un código propio. El cambio lo calcula la API (`recibido − total`). La pantalla calcula total y cambio en centavos.
- **Existencias insuficientes:** si un producto no tiene suficientes unidades, la API responde `409` con un código propio y el producto afectado en el mensaje, y no guarda nada ([RN-004](project-documentation.md#rn-004-----disponibilidad-para-venta)). La restricción de existencias no negativas de la base queda como respaldo.
- **Folio:** se genera en la base con una secuencia nueva (migración) y un formato fijo, por ejemplo `V-00000001`. Una venta revertida consume su número, así que puede haber saltos; no se reutilizan folios. Se registra en el ADR nuevo.
- **Fechas:** la fecha de la venta y de sus movimientos es `clock_timestamp()`, tomada después de los bloqueos ([ADR-022](adr/ADR-022-cambios-de-existencias-con-bloqueo-de-fila.md)).
- **Historial:** paginado en la API, con búsqueda por folio, filtro por usuario y por rango de fechas (`from` incluido y `to` excluido, como instantes), ordenado por defecto de la más reciente a la más antigua y ordenable por fecha y total. Cada fila muestra folio, fecha, usuario, número de artículos y total.
- **Detalle:** folio, fecha, usuario, turno, partidas (producto, cantidad, precio aplicado y subtotal), total, recibido, cambio y los movimientos generados, con enlace a su detalle. El detalle de un movimiento de tipo venta enlaza a su venta, que Inventario dejó pendiente.
- **Respuesta al registrar:** `201` con id, folio, total, recibido y cambio, para que la pantalla muestre el cambio a entregar.
- **Pantalla:**
  - Sin turno abierto, Ventas muestra un aviso con un enlace a Caja (`getOpenCashShift` devuelve `null`).
  - Con turno abierto, la venta se arma buscando productos activos o leyendo su código de barras, ajustando cantidades y quitando partidas. Muestra subtotal por partida y total, avisa si una cantidad supera las existencias conocidas, y pide el importe recibido y muestra el cambio mientras se escribe. La API vuelve a validar todo al confirmar.
  - Tras guardar, muestra folio, total y cambio, y deja la venta vacía para la siguiente.
  - El administrador ve además el historial con tarjetas en pantallas angostas y el detalle de cada venta.

## Reglas y convenciones

- Los límites salen de las tablas y se declaran como constantes en las entidades (`Sale`, `SaleItem`, reutilizando los de `StockMovement` y `CashShift` donde coinciden).
- El formulario valida lo mismo que la API, y la API lo mismo que la entidad y la base.
- Los modelos y DTOs de la API se representan en `shared/types/` a medida que se usan.
- Ventas importa cada componente desde su propio archivo, no desde `shared/ui.tsx`.
- Se respetan las convenciones guardadas para el backend: modelos en `Common/Models/<Feature>Models/`, DTOs en `Api/Contracts/`, `CancellationToken` solo en lecturas pesadas, el repositorio atrapa solo los `SqlState` de negocio, y nunca se registran entidades completas en los logs.
- Las pruebas de integración que abren turnos van en una sola clase, como las de caja, y cada prueba borra sus ventas, turnos y movimientos al terminar.

## Criterios de aceptación

- Un administrador o un encargado registra una venta de uno o más productos en el turno abierto. La venta guarda folio, usuario, fecha, turno, método de pago efectivo, total, recibido y cambio, y cada partida guarda el precio aplicado.
- Las existencias de cada producto bajan en la cantidad vendida y cada cambio queda como movimiento de tipo venta enlazado a la venta, encadenado con los movimientos anteriores.
- Sin turno abierto no se puede vender, y una venta que llega mientras se cierra el turno se incluye en el cierre o se rechaza, nunca queda en un turno cerrado.
- Una venta sin productos, con cantidades no válidas, con productos repetidos, con un importe recibido vacío, negativo o con más de dos decimales se rechaza con `400`.
- Una venta con un producto inexistente (`404`), inactivo, sin existencias suficientes, con un importe recibido menor al total o con un total distinto del esperado (`409`) no guarda nada: ni venta, ni partidas, ni cambios de existencias, ni movimientos.
- Si un paso falla después de empezar a escribir, no queda ningún cambio.
- Dos ventas simultáneas del mismo producto no venden más unidades de las que hay, y sus movimientos quedan encadenados.
- Cambiar el precio de un producto no cambia el importe de las ventas anteriores.
- El administrador consulta el historial paginado, con búsqueda y filtros, y el detalle de una venta con sus partidas y movimientos; si no existe, se le informa.
- Un encargado no ve el historial ni el detalle, y la API rechaza con `403` cualquier intento.
- El corte y el cierre de caja incluyen las ventas registradas desde la pantalla, con sus precios aplicados.
- Los errores de validación, conflicto, permisos y servidor se informan sin perder la venta armada.
- Las pantallas de ventas funcionan en pantallas angostas, con tarjetas en el historial.

## Cómo comprobar que está listo

1. La migración y las funciones nuevas se aplican sobre una base vacía y sobre la actual.
2. Hay pruebas unitarias de las entidades, del servicio (orden de bloqueos, validaciones antes de escribir, orden de escrituras) y de los contratos, y pruebas de integración para: venta de uno y de varios productos, existencias y movimientos resultantes, precio histórico, folio único, sin turno abierto, turno cerrado mientras se vende, `400`, `403`, `404`, cada `409`, reversión completa cuando falla un paso intermedio, ventas simultáneas sobre el mismo producto, venta y cierre de caja simultáneos, historial con sus filtros y detalle, y corte y cierre de caja con ventas registradas por la API.
3. Hay pruebas del frontend para la lógica pura (armado de la venta, total y cambio en centavos) y las llamadas a la API nuevas.
4. `pnpm lint`, `pnpm test` y `pnpm build` terminan sin errores, y `dotnet test` pasa.
5. Con la API y la base locales, se verifica a mano cada criterio de aceptación con un administrador y con un encargado.
6. Las decisiones nuevas que valgan para otros módulos se registran como ADR, empezando por la venta en una transacción con el orden de bloqueos (turno y después productos) y el folio con secuencia.
7. El trabajo se sube a la rama `feature/sales`.

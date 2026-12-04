# Implementar caja de punta a punta

## Objetivo y alcance

Implementar la caja de punta a punta ([RF-022](project-documentation.md#rf-022-----consultar-corte-de-caja), [RF-023](project-documentation.md#rf-023-----registrar-cierre-de-caja), [RF-024](project-documentation.md#rf-024-----abrir-turno-de-caja) y [RN-008](project-documentation.md#rn-008-----turno-de-caja-obligatorio-para-vender)): abrir un turno con su fondo inicial, consultar el turno abierto, registrar el cierre con el efectivo contado, consultar el historial de turnos y el corte de caja. Incluye funciones de PostgreSQL, API y pantalla conectada a la API, con pruebas unitarias y de integración.

Es el paso 5 del [plan de implementación](IMPLEMENTATION_PLAN.md) y va antes de Ventas, porque cada venta pertenece a un turno abierto. El corte y el cierre se calculan con las ventas del turno; mientras Ventas no exista, las pruebas insertan las ventas directamente en la base, y el corte y el cierre con ventas reales se verifican al cerrar Ventas.

Se siguen **estrictamente** los patrones que dejaron productos, usuarios e inventario, tanto en el código como en los ADR. Si algo no encaja en esos patrones, se discute antes de inventar uno nuevo.

Quedan fuera:

- Registrar ventas y validar el turno al vender. Lo hará Ventas, que usará el bloqueo del turno definido aquí.
- Métodos de pago distintos de efectivo. La base solo admite `payment_method = 0`.
- Editar, reabrir o eliminar turnos y cierres. Un cierre es definitivo.
- Movimientos de efectivo dentro del turno (retiros o depósitos) que no sean ventas.
- Conectar las demás pantallas a la API; siguen con datos ficticios. La pantalla de ventas de la demo sigue usando su propia caja ficticia.

## Punto de partida

| Presente en el repositorio | Pendiente |
| --- | --- |
| Tabla `cash_shifts` con usuario que abre, fondo inicial (`DECIMAL(10, 2)`, mayor o igual a cero) y fecha de apertura. Tabla `cash_closings` con turno (`UNIQUE`), efectivo contado (mayor o igual a cero), usuario y fecha de cierre. Tabla `sales` con `cash_shift_id` obligatorio, método de pago (`0` efectivo) y total, e índice `ix_sales_cash_shift_id`. `sale_items` con producto, cantidad y precio aplicado. Transacción con bloqueo de fila de [ADR-022](adr/ADR-022-cambios-de-existencias-con-bloqueo-de-fila.md). | No hay funciones SQL, endpoints ni pruebas de caja. La pantalla de caja es de la demo (datos en `localStorage`) y usa `shared/ui.tsx`. |

## Patrones que se siguen

| Tema | Referencia |
| --- | --- |
| Paginación, filtros y orden en una función SQL, con enum de orden en la API | [ADR-014](adr/ADR-014-paginacion-busqueda-y-orden-en-la-base.md) |
| Unicidad detectada por `UNIQUE`; el repositorio atrapa solo `23505` y lo traduce a `409` | [ADR-015](adr/ADR-015-unicidad-con-restricciones-de-la-base.md) |
| Entidad que protege sus reglas, comando de Application, contratos con las constantes de la entidad y `JsonRequired` | [ADR-017](adr/ADR-017-entidades-con-invariantes-y-contratos.md) |
| `apiRequest`, `usePaginatedList`, `AppRecordViewer` con tarjetas, `AppFormModal`, `AppDetailModal` y un `config` por vista | [ADR-018](adr/ADR-018-llamadas-a-la-api-y-plantilla-de-listas.md) |
| Pruebas del frontend con el runner de Node, en CI | [ADR-020](adr/ADR-020-pruebas-del-frontend-en-ci.md) |
| Enums por nombre en el JSON | [ADR-021](adr/ADR-021-enums-por-nombre-en-json.md) |
| Transacción en el backend con bloqueo de fila | [ADR-022](adr/ADR-022-cambios-de-existencias-con-bloqueo-de-fila.md) |
| Autorización por rol en la API; el frontend solo oculta | [ADR-002](adr/ADR-002-autorizacion-mediante-claims.md) |
| Validación por capas y restricciones en la base | [ADR-003](adr/ADR-003-validacion-por-capas-y-restricciones-bd.md) |

## Decisiones de diseño para esta tarea

- **Capas:** se sigue la secuencia del [plan de implementación](IMPLEMENTATION_PLAN.md): PostgreSQL, backend y frontend.
- **Un solo turno abierto:** la tienda tiene una caja, así que solo puede haber un turno abierto a la vez. Abrir otro mientras hay uno abierto responde `409`. Un turno está abierto mientras no tiene cierre. Como el estado se deriva de `cash_closings`, la base no puede impedir dos turnos abiertos con una restricción. La apertura toma un bloqueo transaccional (`pg_advisory_xact_lock`) antes de comprobar que no haya otro, para que dos aperturas simultáneas no abran dos turnos. Se registra como ADR.
- **Permisos:** abrir turno, consultar el turno abierto y cerrarlo lo hacen el administrador y el encargado. El encargado solo puede cerrar el turno que él abrió; si intenta cerrar el de otro usuario, la API responde `403` con un código propio. El administrador puede cerrar cualquier turno abierto. El historial de turnos, su detalle y el corte son solo para el administrador (`403` para el encargado).
- **Fondo inicial:** obligatorio, de $0.00 a $99,999,999.99 y con dos decimales como máximo. Un campo vacío no equivale a $0.00 (`JsonRequired`). Los límites se declaran como constantes en la entidad.
- **Cierre:** el usuario captura el efectivo contado, con los mismos límites que el fondo. La API calcula el efectivo esperado (fondo más ventas en efectivo del turno), la diferencia (contado menos esperado) y el resultado (`Balanced`, `Shortage` o `Surplus`, por nombre). En la tabla solo se guarda el efectivo contado; el esperado, la diferencia y el resultado se derivan al consultarlo, como indica el modelo de datos.
- **Cierre y ventas simultáneos:** el cierre bloquea la fila del turno (`SELECT … FOR UPDATE`) dentro de su transacción antes de calcular y guardar. Ventas bloqueará la misma fila al registrar una venta. Así una venta no puede entrar en un turno que se está cerrando, y el esperado del cierre incluye todas las ventas del turno. Se agrega a [ADR-022](adr/ADR-022-cambios-de-existencias-con-bloqueo-de-fila.md) o al ADR nuevo.
- **Turno ya cerrado:** un segundo cierre del mismo turno responde `409`. Si dos cierres llegan a la vez, la restricción `UNIQUE` de `cash_closings.cash_shift_id` rechaza el segundo y el repositorio lo traduce a `409` ([ADR-015](adr/ADR-015-unicidad-con-restricciones-de-la-base.md)).
- **Turno abierto:** `GET` del turno abierto devuelve el fondo, el usuario y la fecha de apertura, el número de ventas y el total vendido en efectivo hasta ese momento, y el efectivo esperado. Si no hay turno abierto, responde `404` con un código propio, que la pantalla usa para ofrecer abrir uno.
- **Historial de turnos:** paginado en la API, filtrado por estado (abierto o cerrado) y por rango de fechas de apertura, ordenado por defecto del más reciente al más antiguo. El rango de fechas se envía como en inventario: `from` incluido y `to` excluido, como instantes. Cada fila muestra apertura, cierre, usuarios, fondo, total vendido, esperado, contado, diferencia y resultado.
- **Corte de caja:** el administrador lo consulta de un turno o de un periodo (rango de fechas de las ventas). Devuelve el total vendido y, por producto, la cantidad vendida y el importe, calculados con los precios guardados en `sale_items`. Consultarlo no cambia el turno.
- **Pantalla:**
  - Sin turno abierto, Caja muestra el botón "Abrir turno" con el formulario del fondo inicial.
  - Con turno abierto, muestra el resumen del turno y el botón "Cerrar turno". Al encargado que no abrió el turno no se le muestra el botón, sino un aviso de que solo quien lo abrió o un administrador puede cerrarlo. El formulario de cierre muestra el fondo y el total vendido, y calcula el esperado, la diferencia y el resultado mientras se escribe el efectivo contado. La API vuelve a calcularlos al confirmar.
  - El administrador ve además el historial de turnos con su detalle y el corte de caja.

## Reglas y convenciones

- Los límites salen de la tabla y se declaran como constantes en la entidad.
- El formulario valida lo mismo que la API, y la API lo mismo que la entidad y la base.
- Los modelos y DTOs de la API se representan en `shared/types/` a medida que se usan.
- Caja importa cada componente desde su propio archivo, no desde `shared/ui.tsx`.
- Se respetan las convenciones guardadas para el backend: modelos en `Common/Models/<Feature>Models/`, DTOs en `Api/Contracts/`, `CancellationToken` solo en lecturas pesadas, y nunca se registran entidades completas en los logs.
- Los importes se manejan como `decimal` en el backend y `NUMERIC(10, 2)` en la base; no se usan números de punto flotante para calcular.

## Criterios de aceptación

- Un administrador o un encargado abre un turno capturando el fondo inicial, incluido $0.00. Un fondo vacío, negativo, no numérico o con más de dos decimales se rechaza.
- No se puede abrir un turno mientras otro está abierto, aunque dos aperturas lleguen al mismo tiempo.
- Con un turno abierto, la pantalla muestra el fondo, quién lo abrió, cuándo, el total vendido en efectivo y el efectivo esperado.
- Un encargado cierra el turno que él abrió, y un administrador cierra cualquier turno abierto, capturando el efectivo contado. El sistema muestra el esperado, la diferencia y si la caja quedó cuadrada, con faltante o con sobrante, y guarda el cierre con su usuario y fecha.
- Un encargado no puede cerrar un turno abierto por otro usuario; la API lo rechaza con `403`.
- Un turno sin ventas se cierra con un esperado igual al fondo.
- Un turno cerrado no admite otro cierre, aunque dos cierres lleguen al mismo tiempo.
- El administrador consulta el historial de turnos paginado y filtrado, y el detalle de un turno; si no existe, se le informa.
- El administrador consulta el corte de un turno o de un periodo, con el total y el resumen por producto con los precios aplicados en cada venta.
- Un encargado no ve el historial ni el corte, y la API rechaza con `403` cualquier intento.
- Los errores de validación, conflicto, permisos y servidor se informan sin perder lo escrito en el formulario.
- Las pantallas de caja funcionan en pantallas angostas con tarjetas, como productos.

## Cómo comprobar que está listo

1. Las funciones nuevas se aplican sobre una base vacía y sobre la actual.
2. Hay pruebas unitarias de las entidades, del servicio y de los contratos, y pruebas de integración para abrir un turno (incluido $0.00), consultar el turno abierto con y sin ventas, cerrar con resultado cuadrado, faltante y sobrante, cerrar un turno sin ventas, el historial con sus filtros y el detalle, el corte de un turno y de un periodo, el `400`, el `403` (incluido un encargado que intenta cerrar el turno de otro usuario), el `404`, el `409` al abrir con un turno abierto y al cerrar dos veces, y dos aperturas y dos cierres simultáneos. Las ventas de las pruebas se insertan directamente en la base.
3. Hay pruebas del frontend para la lógica pura (cálculo del esperado, la diferencia y el resultado en el formulario) y las llamadas a la API nuevas.
4. `pnpm lint`, `pnpm test` y `pnpm build` terminan sin errores, y `dotnet test` pasa.
5. Con la API y la base locales, se verifica a mano cada criterio de aceptación con un administrador y con un encargado.
6. Las decisiones nuevas que valgan para otros módulos se registran como ADR, empezando por el turno único con bloqueo transaccional y el bloqueo del turno al cerrar.
7. El trabajo se sube a la rama `feature/cash`.

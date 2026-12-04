# ADR-023: Turno de caja único con bloqueo transaccional y bloqueo del turno al cerrar

* **Estado:** Accepted
* **Fecha:** 2026-12-04
* **Autores:** Equipo del proyecto

## Contexto

La tienda tiene una sola caja, así que solo puede haber un turno abierto a la vez. Un turno está abierto mientras no tiene fila en `cash_closings`: el estado se deriva y ninguna restricción de la base puede impedir dos turnos abiertos. Si dos aperturas comprueban a la vez que no hay turno abierto, las dos lo abren.

Al cerrar, el efectivo esperado es el fondo más las ventas en efectivo del turno (RN-008). Si una venta entra en el turno mientras se calcula el cierre, el esperado guardado no la incluye y la caja no cuadra.

## Opciones consideradas

* **Columna de estado en `cash_shifts` con índice único parcial:** duplica en la tabla un dato que el modelo deriva del cierre, y obliga a mantener los dos sincronizados.
* **Nivel de aislamiento `SERIALIZABLE`:** obliga a reintentar desde la API ante fallos de serialización.
* **Bloqueo transaccional para abrir y bloqueo de fila del turno para cerrar**, dentro de la transacción del servicio, como en [ADR-022](ADR-022-cambios-de-existencias-con-bloqueo-de-fila.md).

## Decisión

* **Apertura:** el servicio abre la transacción con `IUnitOfWork.ExecuteInTransactionAsync`. `lock_cash_register` toma `pg_advisory_xact_lock` con una clave fija que solo vive en esa función. Después `get_open_cash_shift` comprueba que no haya turno abierto y `create_cash_shift` lo guarda. Si hay uno abierto, la API responde `409` (`cash.shift_already_open`).
* **Cierre:** `lock_cash_shift` bloquea la fila del turno (`SELECT … FOR UPDATE`). Luego, en otra sentencia, lee si ya tiene cierre y el total de ventas en efectivo. Al ser otra sentencia, en `READ COMMITTED` ve lo que otra transacción confirmó mientras esta esperaba el bloqueo. El servicio valida (existe `404`, encargado dueño `403`, no cerrado `409`), construye `CashClosing` y `create_cash_closing` lo guarda.
* La restricción `UNIQUE` de `cash_closings.cash_shift_id` queda como red de seguridad: el repositorio atrapa solo `23505` y lo traduce a `409` ([ADR-015](ADR-015-unicidad-con-restricciones-de-la-base.md)).
* Las fechas de apertura y cierre son `clock_timestamp()`, tomadas después del bloqueo, como en ADR-022.
* Solo se guarda el efectivo contado. El esperado, la diferencia y el resultado (`Balanced`, `Shortage`, `Surplus`) se derivan en la API con `CashShift.ExpectedCash` y `CashClosing.ResultOf`, en un solo lugar.

## Consecuencias

* Dos aperturas simultáneas se ejecutan una tras otra: la segunda encuentra el turno de la primera y recibe `409`.
* Dos cierres simultáneos del mismo turno se ejecutan uno tras otro: el segundo encuentra el cierre y recibe `409`.
* **Ventas** debe llamar a `lock_cash_shift` dentro de su transacción antes de guardar la venta, y rechazar la venta si el turno está cerrado. Así una venta espera a que termine un cierre en curso y nunca entra en un turno cerrado, y el esperado de un cierre incluye todas las ventas del turno.
* Las pruebas de integración que abren turnos comparten la regla de un turno abierto en toda la base: van en una sola clase de xUnit, que ejecuta sus pruebas una tras otra, y cada prueba borra sus turnos al terminar.

## Referencias

* [ADR-015](ADR-015-unicidad-con-restricciones-de-la-base.md)
* [ADR-022](ADR-022-cambios-de-existencias-con-bloqueo-de-fila.md)
* [RN-008](../project-documentation.md#rn-008-----turno-de-caja-obligatorio-para-vender)

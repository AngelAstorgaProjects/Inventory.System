# ADR-022: Cambios de existencias en una transacción con bloqueo de fila

* **Estado:** Accepted
* **Fecha:** 2026-12-04
* **Autores:** Equipo del proyecto

## Contexto

Registrar una entrada o un ajuste cambia `products.stock_quantity` y guarda un movimiento con las existencias anteriores y nuevas. Ventas hará lo mismo al descontar existencias. Si dos operaciones leen a la vez las mismas existencias, las dos calculan sobre el mismo valor anterior: una pisa el cambio de la otra y los movimientos dejan de encadenarse. Además, si se guarda el cambio de existencias y falla el movimiento, el historial deja de explicar las existencias.

`IUnitOfWork.ExecuteInTransactionAsync` ya existía en `DbSession`, sin uso.

## Opciones consideradas

* **Todo en una función SQL por operación:** la regla de negocio (producto activo, ajuste sin cambio) se repetiría en SQL y no se podría probar sin base.
* **Concurrencia optimista** (comparar la versión al escribir y reintentar): obliga a reintentar desde la API y a explicar el conflicto al usuario.
* **Transacción en el backend con bloqueo de fila** (`SELECT … FOR UPDATE`) y escrituras en la misma transacción.

## Decisión

* El servicio abre la transacción con `IUnitOfWork.ExecuteInTransactionAsync`. Dentro, `lock_products_stock` lee y bloquea las filas de los productos en orden de `id`, para que dos operaciones con los mismos productos no se bloqueen entre sí. Las filas quedan bloqueadas hasta que la transacción termina.
* El servicio valida con lo leído (producto existente y activo, ajuste con cambio) y construye las entidades `StockMovement` antes de la primera escritura. Si algo falla antes de escribir, la transacción se confirma vacía y solo libera los bloqueos.
* Cada movimiento son dos escrituras que el servicio hace una tras otra en la misma transacción: `update_product_stock` cambia las existencias y `create_stock_movement` guarda el movimiento. Si cualquiera falla, la excepción revierte la transacción completa, incluidas las líneas ya guardadas.
* `update_product_stock` solo actualiza si las existencias siguen siendo las anteriores y devuelve `false` si no. Eso solo pasa si no se bloqueó la fila antes, y el servicio lo trata como un error del programa: lanza una excepción y la transacción se revierte.
* La fecha del movimiento es `clock_timestamp()`, tomada después de obtener el bloqueo. La fecha por defecto (inicio de la transacción) podría fechar antes un movimiento que esperó el bloqueo que el que lo tenía, y el historial los mostraría fuera de orden.
* Las operaciones de varios productos (una entrada) guardan todas sus líneas en la misma transacción: si una falla, no queda ninguna.

## Consecuencias

* Dos operaciones simultáneas sobre el mismo producto se ejecutan una tras otra y sus movimientos quedan encadenados: las existencias nuevas de uno son las anteriores del siguiente.
* Una operación espera mientras otra tiene bloqueado el producto. Por eso una entrada admite como máximo 100 productos.
* Ventas reutiliza `lock_products_stock`, `update_product_stock` y `create_stock_movement` dentro de su propia transacción, enviando el id de la venta.
* La regla de negocio vive en el servicio y en la entidad, y se prueba con dobles del repositorio y de `IUnitOfWork`; la concurrencia se prueba con pruebas de integración.

## Referencias

* [ADR-003](ADR-003-validacion-por-capas-y-restricciones-bd.md)
* [ADR-017](ADR-017-entidades-con-invariantes-y-contratos.md)

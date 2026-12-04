# ADR-015: Unicidad y conflictos detectados por las restricciones de la base

* **Estado:** Accepted
* **Fecha:** 2026-12-04
* **Autores:** Equipo del proyecto

## Contexto

Algunos datos deben ser únicos, como el código de barras de un producto (RN-002). Repetirlo debe responder `409` con un mensaje claro, no `500`. Por convención, los repositorios no atrapan excepciones.

## Opciones consideradas

* **Consultar antes de escribir** con una función `check` y su método en el repositorio: dos peticiones simultáneas pueden pasar la consulta y una termina en `500` por la restricción; además agrega una ida a la base y más código.
* **Detectar el conflicto dentro de la función SQL** con `ON CONFLICT` o un bloque `EXCEPTION`: no sirve igual para `UPDATE` y obliga a devolver códigos de estado desde SQL.
* **Dejar que la restricción `UNIQUE` falle y traducir el error en el repositorio.**

## Decisión

La restricción `UNIQUE` de la tabla es la única verificación. Las funciones SQL hacen el `INSERT` o `UPDATE` normal.

El repositorio atrapa solo el `SqlState` que representa un caso de negocio (`23505`, `UniqueViolation`) y lo devuelve como un resultado: `null` al crear y un enum al editar (`UpdateProductResult`). Cualquier otra excepción sigue hasta el manejador global. El servicio traduce el resultado a un error de tipo `Conflict`, que la API responde con `409`.

## Consecuencias

* No hay carrera entre dos escrituras simultáneas y la regla vive en un solo lugar.
* Mientras la tabla tenga una sola restricción `UNIQUE` además de la llave primaria, basta filtrar por `SqlState`. Si se agrega otra, el repositorio debe filtrar también por `ConstraintName`.
* Si el método llega a ejecutarse dentro de una transacción más amplia, el error atrapado deja esa transacción abortada y habrá que revisar el manejo.

## Referencias

* [ADR-003](ADR-003-validacion-por-capas-y-restricciones-bd.md)
* [Manejo de errores](../project-documentation.md#13-manejo-de-errores)

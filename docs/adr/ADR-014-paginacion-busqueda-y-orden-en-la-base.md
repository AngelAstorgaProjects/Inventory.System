# ADR-014: Paginación, búsqueda y orden en la base de datos

* **Estado:** Accepted
* **Fecha:** 2026-12-04
* **Autores:** Equipo del proyecto

## Contexto

Las listas (productos y las que vendrán) necesitan paginación, búsqueda, filtros y orden. Hacerlo en el frontend obliga a descargar todas las filas. La API y el frontend deben usar los mismos nombres de parámetros, y el orden no puede aceptar texto libre que llegue a SQL.

## Opciones consideradas

* **Paginación:** `page` y `pageSize` frente a `skip` y `take`. Se toma `page` y `pageSize`, que ya usan `PaginationFilters` y `PaginationResult` del frontend.
* **Total de filas:** `COUNT(*) OVER()` en la misma consulta frente a un `SELECT COUNT(*)` aparte. El segundo repite el recorrido y agrega una ida a la base en cada página.
* **Llave de orden:** texto libre (como en otros proyectos del equipo, donde un valor desconocido se ignora sin avisar) frente a un enum por recurso.

## Decisión

* Cada lista tiene una función SQL `get_paginated_<recurso>` que recibe página, tamaño, búsqueda, filtros y orden, y devuelve las filas con `total_count` calculado con `COUNT(*) OVER()`. Los parámetros no tienen valores por defecto: el repositorio los envía todos.
* La API recibe la consulta en un contrato con `page` ≥ 1 y `pageSize` entre 1 y 100. El orden usa un enum por recurso (por ejemplo `ProductOrderBy`) y `ListSortDirection`. Se envían por nombre en la URL (`orderBy=UnitPrice&orderDirection=Descending`) y un valor desconocido responde `400`.
* El repositorio envía a SQL el nombre del enum sin mapearlo, y la función lo compara en minúsculas. El orden siempre termina con una columna única para que las páginas no repitan ni salten filas.
* La búsqueda usa `ILIKE` y el repositorio escapa `%`, `_` y `\` con `SqlHelper.EscapeLike`.
* Una página posterior a la última devuelve `total = 0`, porque el total viaja con las filas. El frontend, al recibir una página vacía con `page > 1`, vuelve a la página 1.

## Consecuencias

* Las listas no descargan más filas de las que muestran y el total sale en la misma consulta.
* Renombrar un valor de un enum de orden obliga a cambiar el texto que compara la función SQL.
* Cada lista nueva repite el patrón: función SQL, contrato de consulta con `ToFilters()`, filtros que heredan de `PaginationFilters` y resultado `PaginationResult<T>`.
* Si una tabla crece hasta que contar todas las coincidencias sea lento, habrá que agregar índices o reconsiderar el total exacto.

## Referencias

* [ADR-003](ADR-003-validacion-por-capas-y-restricciones-bd.md)

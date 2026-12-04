# ADR-018: Llamadas a la API y plantilla de listas en el frontend

* **Estado:** Accepted
* **Fecha:** 2026-12-04
* **Autores:** Equipo del proyecto

## Contexto

Productos es la primera vista conectada a la API y sirve de plantilla para las demás ([tarea actual](../CURRENT_TASK.md)). Cada vista necesita lo mismo: pedir una página con filtros, mostrar errores en español, una versión para celular, un formulario de alta y edición y un detalle. [ADR-011](ADR-011-cliente-http-rutas-y-sesion-frontend.md) fija `apiFetch`, pero no cómo se manejan los errores ni cómo se arma una vista.

## Opciones consideradas

* **Cada vista con su propia lógica:** sin abstracciones, pero cada módulo repetiría la carga, los errores y los modales, y divergirían.
* **Una librería de datos** (por ejemplo TanStack Query): caché y reintentos, pero agrega una dependencia y otra forma de pensar el estado para listas que no necesitan caché.
* **Funciones y componentes propios sobre `apiFetch` y Ant Design.**

## Decisión

* **`apiRequest<T>`** envuelve `apiFetch`: devuelve el JSON o lanza un `ApiError` con `status`, `code` y un mensaje para el usuario. Usa el título de la API si trae `code` de negocio o si es un `500`, y un mensaje propio en los demás casos (`400`, `403`, `404`, `429` y sin conexión); el título de validación de ASP.NET está en inglés. Una petición cancelada se relanza tal cual.
* **`toQueryString`** arma la consulta de los `GET` y omite los valores vacíos. Los filtros son planos, con los mismos nombres que la API ([ADR-014](ADR-014-paginacion-busqueda-y-orden-en-la-base.md)).
* **`usePaginatedList`** pide la página cuando cambian los filtros, cancela la petición anterior, vuelve a la página 1 en cualquier cambio que no sea de página o si recibe una página vacía, y expone `reload()`.
* **Componentes genéricos** en `shared/ui/`: `AppRecordViewer` (encabezado, tabla, tarjetas en pantallas angostas y error), `AppCardList`, `AppFormModal` (no se cierra ante un error y asigna errores de la API a campos por `code`) y `AppDetailModal` (pide el registro por `id`).
* **Cada vista** se organiza por acción (`list/`, `form/`, `detail/`) y declara en un `config` sus textos, columnas, filtros iniciales, reglas del formulario y acciones por fila. Las columnas ordenables usan como `key` el valor del enum de orden de la API.
* **`useFeedback`** acepta acciones síncronas y asíncronas y muestra los avisos con `message` de Ant Design.

## Consecuencias

* Una vista nueva solo escribe su `config`, su tarjeta, sus campos y sus llamadas a la API.
* Las funciones que recibe `AppDetailModal` (`load`) y `usePaginatedList` deben ser estables, como una función del módulo: si cambian en cada render, se vuelve a pedir la información.
* No hay caché: cada visita a una lista vuelve a pedir los datos.
* Los errores por campo de un `400` no se leen; el formulario valida las mismas reglas antes de enviar.

## Criterios para reconsiderar la decisión

Reevaluar si varias vistas necesitan compartir datos ya cargados, actualizaciones en segundo plano o trabajar sin conexión.

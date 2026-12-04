# ADR-011: Cliente HTTP, rutas y estado de sesión del frontend

* **Estado:** Accepted
* **Fecha:** 2026-12-03
* **Autores:** Equipo del proyecto

## Contexto

El frontend necesita llamar a la API con el access token, renovarlo ante un `401`, proteger rutas y compartir la sesión entre componentes. Hoy las rutas se manejan con `location.hash`.

## Opciones consideradas

* **`fetch` con un wrapper propio:** sin dependencias; el equipo escribe el equivalente a los interceptores.
* **axios:** trae interceptores y manejo de errores y JSON; agrega una dependencia. La renovación con reintento habría que escribirla igual.

## Decisión

* Cliente HTTP: `fetch` mediante un wrapper `apiFetch`.
* Rutas: `react-router`, con un componente que exige sesión.
* Sesión: Context de React, sin librería de estado global.

## Consecuencias

* Las llamadas a la API deben pasar por `apiFetch`; un `fetch` directo omite el token y la renovación.
* El rol puede ocultar menús o bloquear rutas, pero la autorización la hace la API ([ADR-002](ADR-002-autorizacion-mediante-claims.md)).

## Criterios para reconsiderar la decisión

Reevaluar si se necesita progreso de subida o el wrapper acumula demasiadas responsabilidades.

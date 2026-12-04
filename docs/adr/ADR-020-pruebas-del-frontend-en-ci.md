# ADR-020: Pruebas del frontend con el runner de Node y su ejecución en CI

* **Estado:** Accepted
* **Fecha:** 2026-12-04
* **Autores:** Equipo del proyecto

## Contexto

El frontend tiene lógica que conviene probar sin navegador: el cliente HTTP, la renovación de sesión, la construcción de consultas y la conversión de errores y de la paginación. `Frontend build` solo ejecutaba `pnpm lint` y `pnpm build`.

## Opciones consideradas

* **Vitest con Testing Library:** permite renderizar componentes de React, pero agrega dependencias y configuración.
* **El runner de Node** (`node --experimental-strip-types --test`): sin dependencias; ejecuta TypeScript quitando los tipos, pero no renderiza React ni carga sintaxis que no se pueda borrar.

## Decisión

* Las pruebas del frontend usan el runner de Node con archivos `tests/*.test.mjs` (`pnpm test`).
* Se prueba la lógica pura y las llamadas a la API con `fetch` simulado. Los componentes y hooks de React se verifican en el navegador.
* `Frontend build` ejecuta `pnpm test` entre `pnpm lint` y `pnpm build` en los pull requests a `develop` y `main`.

## Consecuencias

* El código que cargan las pruebas no puede usar en tiempo de ejecución sintaxis que Node no borra, como los valores de un `enum` de TypeScript: se importan solo como tipo o se usan sus textos (por ejemplo `"Descending"` en `tableChangeToFilters`).
* Los modales, formularios y hooks no tienen pruebas automáticas.

## Criterios para reconsiderar la decisión

Reevaluar si la lógica en componentes crece al punto de necesitar pruebas de renderizado.

## Referencias

* [ADR-012](ADR-012-pruebas-automatizadas-y-ci.md)

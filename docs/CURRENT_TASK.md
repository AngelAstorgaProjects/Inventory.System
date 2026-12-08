# Exportar el reporte de movimientos a Excel

## Objetivo y alcance

Permitir que el administrador exporte a Excel los movimientos de un periodo, incluidas las ventas ([RF-020](project-documentation.md#rf-020-----generar-reporte)). Es el paso 7 del [plan de implementación](IMPLEMENTATION_PLAN.md).

Quedan fuera:

- Reportes programados, reintentos y registro de fallos ([RF-021](project-documentation.md#rf-021-----programar-reporte)), hasta elegir el hosting.
- Una pantalla de Reportes: Movimientos ya tiene los filtros. Se eliminó la pantalla de demostración.
- Filtrar por varios tipos a la vez: es uno o todos, como en la lista.

## Decisiones de diseño

- **Botón en Movimientos:** exporta lo que cumple los filtros aplicados (búsqueda, tipo y periodo), sin paginación y del más reciente al más antiguo. Sin un periodo válido, el botón está deshabilitado.
- **Endpoint:** `GET /api/inventory/movements/export`, solo para el administrador. `from` (incluido), `to` (excluido) y `timeZone` son obligatorios.
- **Zona horaria:** Excel no guarda zona horaria y la API puede correr en UTC, así que el navegador envía su zona IANA y las fechas se escriben en hora local.
- **Precio:** el de la partida de la venta, no el precio actual del producto.
- **Límite:** 50,000 movimientos (`InventoryService.ReportMaxRows`), porque el archivo se arma en memoria. Con más, la API responde `400` con `inventory.report_too_large` y no genera el archivo. Medido con 50,000 filas: unos 4 segundos y 290 MB de memoria como máximo en todo el proceso de prueba.
- **Librería:** ClosedXML (MIT), solo en Infrastructure, detrás de `IStockMovementReportBuilder`.

## Criterios de aceptación

- El archivo tiene todos los movimientos del periodo, aunque ocupen varias páginas de la lista, y ninguno de fuera.
- El encabezado indica el periodo, el tipo y la búsqueda utilizados, y el nombre del usuario que generó el reporte.
- Las ventas muestran folio, precio aplicado e importe; los demás movimientos dejan esas columnas vacías.
- Un nombre o motivo que empieza con `=` se guarda como texto, no como fórmula.
- Un encargado recibe `403`; un periodo incompleto o una zona horaria que no existe, `400`.
- Si la exportación falla, la pantalla muestra el error y conserva los filtros.

## Cómo comprobar que está listo

1. La migración y la función se aplican sobre una base vacía y sobre la actual.
2. `dotnet test`, `pnpm lint`, `pnpm test` y `pnpm build` terminan sin errores.
3. Con la API y la base locales, se exporta un periodo con entradas, ajustes y ventas, y se abre el archivo en Excel.

# Conectar Inicio a la API

## Objetivo y alcance

Mostrar en Inicio los datos reales del negocio: ventas de hoy y de la semana, productos activos, qué productos tienen existencias bajas y si la caja está abierta. Es la última pantalla con datos ficticios, y ya nada en ella avisa que lo son.

No hay un requerimiento para esta pantalla. Esta tarea lo agrega como RF-026 en la [documentación del proyecto](project-documentation.md#3-requerimientos-funcionales).

Quedan fuera:

- Elegir otro periodo, comparar con semanas anteriores o agregar gráficas nuevas.
- Configurar el límite de existencias bajas, en general o por producto.
- Actualizar los datos solos mientras la pantalla está abierta.
- Cambiar el estilo de las tarjetas y de la gráfica.

## Punto de partida

| Presente en el repositorio | Pendiente |
| --- | --- |
| `DashboardPage.tsx` con las tarjetas y la gráfica. `GET /api/cash/shifts/open`, que devuelve el turno abierto. Índice `ix_sales_created_at` para las ventas por periodo. La zona horaria del navegador ya se envía y se valida en la exportación a Excel. | No hay función SQL, endpoint ni pruebas del resumen. La pantalla lee `src/data/` (datos de demostración y `localStorage`). `InventoryApp.tsx` toma de ahí también el nombre y el rol del usuario. |

## Decisiones de diseño

- **Permisos:** Inicio es solo para el administrador, porque la API ya le niega al encargado el historial de ventas. El encargado no ve Inicio en el menú, y los enlaces a esa pantalla lo llevan a Ventas.
- **Tarjetas:** son cuatro, con el estilo actual:
  - **Ventas de hoy:** importe, número de ventas y lo vendido ayer en todo el día.
  - **Productos activos:** cuántos hay y el total del catálogo.
  - **Existencias bajas:** cuántos productos hay.
  - **Turno de caja:** abierto o cerrado; si está abierto, quién lo abrió y desde cuándo. Ocupa el hueco que dejó la tarjeta de Discrepancias.
- **Gráfica:** conserva su diseño y agrega el total de los 7 días junto al título.
- **Endpoint:** `GET /api/dashboard?timeZone=...` devuelve ventas, productos y existencias bajas en una sola respuesta. Un encargado recibe `403`; sin zona horaria o con una que no existe, la API responde `400`. El turno se consulta con el endpoint de Caja que ya existe.
- **Cálculo en la base:** los totales se calculan en funciones SQL. La pantalla no descarga ventas ni productos para sumarlos.
- **Días:** "hoy" y los últimos 7 días, incluido hoy, se calculan en la zona horaria del navegador. Un día sin ventas aparece con $0.00.
- **Ventas:** se suma el total guardado de cada venta, así que cambiar el precio de un producto no altera los importes.
- **Existencias bajas:** productos activos con 5 unidades o menos, incluidos los agotados, como muestra hoy la pantalla. El límite es una constante del backend, y la API lo devuelve para que el texto no lo repita.
- **Lista de existencias bajas:** reemplaza el bloque "Para revisar", incluido el consejo "Un buen hábito". Muestra el nombre y las unidades de cada producto, primero los que tienen menos. Es solo informativa, sin enlaces ni acciones. Muestra hasta 8 productos y, si hay más, indica cuántos faltan. Sin existencias bajas, lo dice.
- **Actividad reciente:** se quita. Esa información ya está en Movimientos.
- **Errores:** el resumen y el turno se cargan por separado. Si falla el resumen, la pantalla muestra el error y no muestra cifras; si falla el turno, solo esa tarjeta lo indica. Mientras cargan no se muestran ceros ni "cerrado", porque parecerían datos reales.
- **Datos de demostración:** se eliminan `src/data/` y sus pruebas (`inventory.test.mjs` y `sessionActor.test.mjs`). El nombre y el rol salen de la sesión. Los datos viejos que queden en `localStorage` ya no se leen.

## Criterios de aceptación

- Las ventas de hoy coinciden, en importe y número, con el historial de ventas filtrado por hoy.
- La gráfica muestra 7 días, la suma de cada uno coincide con sus ventas, y el total, con la suma de los 7.
- Lo vendido ayer coincide con el historial de ventas filtrado por ese día.
- Al abrir o cerrar un turno y volver a Inicio, la tarjeta de caja muestra el estado correcto.
- Una venta cerca de la medianoche cuenta en el día local correcto.
- Los productos activos y las existencias bajas coinciden con Productos; los desactivados no cuentan como existencias bajas.
- La lista muestra los productos con existencias bajas, del que tiene menos al que tiene más, y no permite ninguna acción.
- La pantalla ya no muestra "Para revisar", "Un buen hábito" ni "Actividad reciente".
- Registrar una venta y volver a Inicio muestra los datos actualizados.
- Con la base vacía, la pantalla muestra ceros y avisa que no hay existencias bajas, sin errores.
- Un encargado no ve Inicio, y la API le responde `403`.
- No queda código que use datos de demostración.

## Cómo comprobar que está listo

1. Las funciones se aplican sobre una base vacía y sobre la actual.
2. Hay pruebas de integración para los totales, los días sin ventas, el cambio de día en la zona horaria, los productos desactivados, el orden y el límite de la lista, `400`, `401` y `403`, y pruebas del frontend para la llamada a la API.
3. `dotnet test`, `pnpm lint`, `pnpm test` y `pnpm build` terminan sin errores.
4. Con la API y la base locales, se comparan los datos de Inicio con Ventas y Productos, en tamaño de escritorio y de celular, con un administrador y con un encargado.
5. Se actualizan el [plan de implementación](IMPLEMENTATION_PLAN.md) y los listados de pruebas de `docs/testing`.

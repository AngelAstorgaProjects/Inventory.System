# Implementar inventario de punta a punta

## Objetivo y alcance

Implementar la gestión de inventario de punta a punta ([RF-012](project-documentation.md#rf-012-----registrar-entrada-de-inventario), [RF-013](project-documentation.md#rf-013-----ajustar-existencias), [RF-015](project-documentation.md#rf-015-----consultar-historial-de-movimientos-de-inventario), [RF-016](project-documentation.md#rf-016-----consultar-detalle-de-movimiento) y [RN-003](project-documentation.md#rn-003-----existencias-no-negativas)): registrar entradas, ajustar existencias y consultar el historial y el detalle de movimientos. Incluye funciones de PostgreSQL, API y pantalla conectada a la API, con pruebas unitarias y de integración.

Es el paso 4 del [plan de implementación](IMPLEMENTATION_PLAN.md) y va antes de Caja y Ventas, porque Ventas usará Inventario para descontar existencias.

Se siguen **estrictamente** los patrones que dejaron productos y usuarios, tanto en el código como en los ADR. Si algo no encaja en esos patrones, se discute antes de inventar uno nuevo.

Quedan fuera:

- Crear movimientos de tipo venta (`2`). Los registrará Ventas dentro de su propia transacción. El historial y el detalle sí los muestran si existen, pero el enlace a la venta de origen se agrega cuando exista el detalle de venta.
- Consultar existencias ([RF-014](project-documentation.md#rf-014-----consultar-existencias)): ya lo cubren la lista y el detalle de productos.
- Editar o eliminar movimientos. El historial es de solo lectura.
- Conectar las demás pantallas a la API; siguen con datos ficticios.

## Punto de partida

| Presente en el repositorio | Pendiente |
| --- | --- |
| Tabla `stock_movements` con producto, usuario, venta opcional, tipo (`0` entrada, `1` ajuste, `2` venta), existencias anteriores y nuevas, motivo y fecha. Restricciones de existencias no negativas, de que las existencias cambien y de tipo válido, e índice por producto. `products.stock_quantity` se muestra en productos y no se edita ahí. `IUnitOfWork.ExecuteInTransactionAsync`, implementado en `DbSession` y aún sin uso. | No hay funciones SQL, endpoints ni pruebas de inventario. La pantalla de movimientos es de la demo (datos en `localStorage`) y usa `shared/ui.tsx`. |

## Patrones que se siguen

| Tema | Referencia |
| --- | --- |
| Paginación, búsqueda, filtros y orden en una función SQL, con enum de orden en la API | [ADR-014](adr/ADR-014-paginacion-busqueda-y-orden-en-la-base.md) |
| Entidad que protege sus reglas, comando de Application, contratos con las constantes de la entidad y `JsonRequired` | [ADR-017](adr/ADR-017-entidades-con-invariantes-y-contratos.md) |
| `apiRequest`, `usePaginatedList`, `AppRecordViewer` con tarjetas, `AppFormModal`, `AppDetailModal` y un `config` por vista | [ADR-018](adr/ADR-018-llamadas-a-la-api-y-plantilla-de-listas.md) |
| Pruebas del frontend con el runner de Node, en CI | [ADR-020](adr/ADR-020-pruebas-del-frontend-en-ci.md) |
| Enums por nombre en el JSON (`Entry`, `Adjustment`, `Sale`) | [ADR-021](adr/ADR-021-enums-por-nombre-en-json.md) |
| Autorización por rol en la API; el frontend solo oculta | [ADR-002](adr/ADR-002-autorizacion-mediante-claims.md) |
| Validación por capas y restricciones en la base | [ADR-003](adr/ADR-003-validacion-por-capas-y-restricciones-bd.md) |

## Decisiones de diseño para esta tarea

- **Capas:** se sigue la secuencia del [plan de implementación](IMPLEMENTATION_PLAN.md): PostgreSQL, backend y frontend.
- **Permisos:** todo el módulo es solo para el administrador: registrar entradas, ajustar existencias y consultar el historial y el detalle. Un encargado recibe `403` en cualquier endpoint de inventario, y el menú le oculta la opción.
- **Concurrencia con transacción en el backend:** registrar una entrada o un ajuste cambia `products.stock_quantity` y guarda su movimiento. Ambas escrituras se hacen dentro de `IUnitOfWork.ExecuteInTransactionAsync`: si una falla, no queda ninguna. Para que dos operaciones simultáneas sobre el mismo producto no calculen sobre el mismo valor anterior, la lectura de las existencias bloquea la fila del producto (`SELECT … FOR UPDATE`) dentro de esa transacción. Las existencias anteriores y nuevas del movimiento salen de esa lectura. Ventas reutilizará este mismo mecanismo. Se registra como ADR.
- **Entrada de varios productos:** una entrada lleva una o varias líneas (producto y cantidad) y un motivo opcional común a todas. Cada producto debe existir y estar activo, y cada cantidad debe estar entre 1 y 9,999,999. Una entrada admite hasta 100 líneas, para que una petición no bloquee cientos de productos a la vez. Un producto no puede repetirse en la misma entrada (`400`). Todas las líneas se registran en una sola transacción: si una falla, no se guarda ninguna. Cada línea deja su propio movimiento. Las filas de los productos se bloquean en orden de id para que dos entradas simultáneas con los mismos productos no se bloqueen entre sí.
- **Ajuste:** el administrador indica la cantidad real (mayor o igual a cero) y un motivo obligatorio. Si la cantidad real es igual a la registrada, no hay ajuste que hacer y la API lo rechaza con un error de negocio.
- **Motivo:** hasta 500 caracteres, en la entidad, el contrato, el formulario y la columna `reason` (hoy `VARCHAR` sin límite; se limita con una migración).
- **Producto inactivo:** no aparece en el selector de productos del formulario, que busca con `GET /api/products` e `isActive=true`. Si aun así se envía, la API rechaza la entrada o el ajuste con un error de negocio (`409`). Sus movimientos anteriores siguen apareciendo en el historial.
- **Historial:** se filtra por tipo de movimiento y por rango de fechas, se pagina en la API y se ordena por defecto del más reciente al más antiguo.
- **Pantalla:** los botones "Registrar entrada" y "Ajustar existencias" viven en el encabezado de movimientos.
  - El formulario de entrada tiene un selector de producto (búsqueda en `GET /api/products` con `isActive=true`) que agrega una línea por producto, cada una con su cantidad. Cada lectura del código de barras agrega la línea del producto leído; si ese producto ya está en la entrada, le suma 1 a su cantidad en lugar de repetirlo. Las líneas se pueden quitar antes de guardar.
  - El ajuste es de un solo producto, con la cantidad real y el motivo.
  - En la fila de productos, "Registrar entrada" y "Ajustar existencias" abren los mismos formularios con el producto ya elegido.
- **Lecturas:** el historial y el detalle usan modelos de lectura con el nombre del producto y del usuario responsable, la cantidad modificada (nuevas menos anteriores), el tipo, el motivo y la fecha.
- **Endpoints:** `GET /api/inventory/movements`, `GET /api/inventory/movements/{id}`, `POST /api/inventory/entries` (`201` con un id por línea, en el mismo orden) y `POST /api/inventory/adjustments` (`201` con `Location` al detalle).
- **Producto inexistente:** una entrada o un ajuste con un producto que no existe responde `404` (`product.not_found`) y no guarda nada.
- **Rango de fechas:** la API recibe `from` (incluido) y `to` (excluido) como instantes. El frontend elige días locales y envía el inicio del primer día y el del día siguiente al último. El historial también busca por nombre o código de barras del producto y se puede ordenar por fecha o producto.
- **Fecha del movimiento:** se toma después de obtener el bloqueo, para que el historial muestre los movimientos simultáneos en el orden en que se encadenan ([ADR-022](adr/ADR-022-cambios-de-existencias-con-bloqueo-de-fila.md)).

## Reglas y convenciones

- Los límites salen de la tabla y se declaran como constantes en la entidad.
- El formulario valida lo mismo que la API, y la API lo mismo que la entidad y la base.
- Los modelos y DTOs de la API se representan en `shared/types/` a medida que se usan.
- Inventario importa cada componente desde su propio archivo, no desde `shared/ui.tsx`.
- Se respetan las convenciones guardadas para el backend: modelos en `Common/Models/<Feature>Models/`, DTOs en `Api/Contracts/`, `CancellationToken` solo en lecturas pesadas, y nunca se registran entidades completas en los logs.

## Criterios de aceptación

- El administrador registra una entrada de uno o varios productos activos, eligiéndolos en el selector o leyendo su código de barras, y las existencias de cada uno aumentan en su cantidad.
- Si una línea de la entrada falla (producto inactivo, inexistente o cantidad fuera de rango), no se guarda ninguna.
- El administrador ajusta las existencias de un producto activo a la cantidad real indicando el motivo.
- Cada entrada y ajuste deja un movimiento con el producto, el tipo, las existencias anteriores y nuevas, el usuario responsable y la fecha. Los movimientos anteriores no cambian.
- Dos operaciones simultáneas sobre el mismo producto dejan las existencias correctas y movimientos encadenados (las existencias nuevas de uno son las anteriores del siguiente).
- Si falla el registro del movimiento, las existencias no cambian.
- No se puede dejar un producto con existencias negativas, registrar una entrada con cantidad cero o negativa, ni ajustar sin motivo.
- El administrador consulta el historial de movimientos paginado y filtrado, y el detalle de un movimiento; si no existe, se le informa.
- Un encargado no ve el módulo de inventario, y la API rechaza con `403` cualquier intento.
- Los errores de validación, conflicto, permisos y servidor se informan sin perder lo escrito en el formulario.
- Las pantallas de inventario funcionan en pantallas angostas con tarjetas, como productos.

## Cómo comprobar que está listo

1. Las funciones nuevas se aplican sobre una base vacía y sobre la actual.
2. Hay pruebas unitarias de la entidad, del servicio y de los contratos, y pruebas de integración para registrar entradas de uno y de varios productos y ajustes, consultar el historial con sus filtros y el detalle, el `400` (incluido un producto repetido en la entrada), el `403`, el `404`, el producto inactivo, la reversión de toda la entrada cuando falla una línea y dos operaciones simultáneas sobre el mismo producto.
3. Hay pruebas del frontend para la lógica pura y las llamadas a la API nuevas.
4. `pnpm lint`, `pnpm test` y `pnpm build` terminan sin errores, y `dotnet test` pasa.
5. Con la API y la base locales, se verifica a mano cada criterio de aceptación con un administrador y con un encargado.
6. Las decisiones nuevas que valgan para otros módulos se registran como ADR, empezando por la transacción con bloqueo de fila.
7. El trabajo se sube a la rama `feature/inventory`.

# Implementar productos de punta a punta y reconstruir la plantilla del frontend

## Objetivo y alcance

Implementar la gestión de productos de punta a punta ([RF-007](project-documentation.md#rf-007-----registrar-producto) a [RF-011](project-documentation.md#rf-011-----cambiar-estado-de-producto), [RN-002](project-documentation.md#rn-002-----identificación-única-de-productos) y [RN-003](project-documentation.md#rn-003-----existencias-no-negativas)): funciones de PostgreSQL, API y pantalla de productos conectada a la API.

En la misma tarea se reconstruye la plantilla del frontend tomando productos como base: se terminan los componentes genéricos que haga falta (tabla, botón, select, etc.) y se rehace la pantalla de productos con esos componentes. El objetivo es que las siguientes vistas se reconstruyan siguiendo el mismo patrón.

Quedan fuera:

- El escaneo con código de barras. El código de barras sigue siendo un dato del producto que se escribe a mano.
- Conectar las demás pantallas a la API; siguen con datos ficticios.
- Las entradas y ajustes de inventario (RF-012 y RF-013), que pertenecen al módulo de inventario.
- Eliminar `shared/ui.tsx`. Productos deja de usarlo, pero las demás vistas lo siguen usando; se elimina cuando todas estén reconstruidas.

## Punto de partida

| Presente en el repositorio | Pendiente |
| --- | --- |
| Tabla `products` con nombre, precio, existencias, estado y código de barras único y obligatorio. Autenticación de punta a punta, `apiFetch` y rutas protegidas. Componentes en `shared/ui/` (`AppTable`, `AppSelect`, `SearchField`, `RowActionsMenu`, `AppRecordViewer`, átomos de texto). | No hay funciones SQL, endpoints ni pruebas de productos. La pantalla de productos usa datos ficticios en `localStorage`. `shared/ui.tsx` mezcla exportaciones con componentes propios, y `SearchField` está duplicado ahí y en `molecules/`. |

## Las vistas de la demo no son una referencia

Las vistas actuales son un prototipo. **Cualquier convención usada en ellas** (estructura de archivos, nombres, componentes, estilos, textos, uso del rol, manejo de estado o de errores) **es susceptible de cambiar** sin compatibilidad hacia atrás. La convención válida es la que quede en productos al cerrar esta tarea, y las demás vistas se adaptarán a ella cuando se reconstruyan.

## Decisiones de diseño para esta tarea

- **Capas:** se sigue la secuencia del [plan de implementación](IMPLEMENTATION_PLAN.md): PostgreSQL, backend y frontend.
- **Permisos:** cualquier usuario con sesión consulta productos y su detalle; solo el administrador registra, edita y cambia el estado. La API lo valida; el frontend solo oculta las acciones.
- **Unicidad:** el código de barras es único entre todos los productos, activos e inactivos, como ya exige la tabla y ahora dice RN-002. La API responde `409` si se repite.
- **Existencias:** un producto se registra con existencias en 0. Se muestran en la consulta y el detalle, pero no se editan desde productos; se cargan con las entradas del módulo de inventario, que dejan su movimiento.
- **Sin descripción:** la tabla `products` no tiene esa columna y no se agrega; la pantalla deja de mostrarla.
- **Paginación, búsqueda y filtro por estado:** los hace la API.
- **Frontend:** las llamadas pasan por `apiFetch`. Los componentes genéricos envuelven Ant Design y viven en `shared/ui/` (átomos, moléculas, organismos). Un componente entra en `shared` si productos lo necesita y es genérico; lo específico de productos se queda en `features/products/`.

## Reglas y convenciones

- Organización por funcionalidad y acción, como en `features/auth/login/`.
- El formulario valida lo mismo que la API y la base: nombre obligatorio (máximo 100), precio mayor o igual a 0 con dos decimales y código de barras obligatorio (máximo 50).
- Los modelos y DTOs de la API se representan en `shared/types/` a medida que se usan.
- Productos importa cada componente desde su propio archivo, no desde `shared/ui.tsx`.

## Criterios de aceptación

- Un usuario con sesión ve la lista de productos con nombre, código, precio, existencias y estado, y puede buscar por nombre o código y filtrar por estado.
- Un usuario con sesión consulta el detalle de un producto; si no existe, se le informa.
- El administrador registra un producto con datos válidos y aparece en la lista.
- No se puede registrar ni editar un producto con un código de barras que ya usa otro; se muestra un mensaje claro.
- El administrador edita un producto sin alterar sus existencias ni su historial de movimientos.
- El administrador activa y desactiva productos; el cambio no modifica ventas ni movimientos.
- Un vendedor no ve las acciones de administración, y la API las rechaza con `403` si las intenta.
- Los errores de validación, conflicto, permisos y servidor se informan sin perder lo escrito en el formulario.
- La pantalla de productos usa solo componentes de `shared/ui/` y de su propia carpeta, sin importar `shared/ui.tsx`.

## Cómo comprobar que está listo

1. Las migraciones y funciones nuevas se aplican sobre una base vacía y sobre la actual.
2. Hay pruebas unitarias y de integración del backend para registrar, editar, consultar y cambiar estado, incluidos el conflicto de código, el `403` y el `404`.
3. `pnpm lint` y `pnpm build` terminan sin errores, y `dotnet test` pasa.
4. Con la API y la base locales, se verifica a mano cada criterio de aceptación con un administrador y con un vendedor.
5. El trabajo se sube a la rama `feature/products`.

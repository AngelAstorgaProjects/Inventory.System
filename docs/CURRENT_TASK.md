# Implementar el inicio de sesión en el frontend, conectado a la API

## Objetivo y alcance

Reemplazar el acceso de demostración por un inicio de sesión real contra la API ([RF-001](project-documentation.md#rf-001-----inicio-de-sesión), [RF-002](project-documentation.md#rf-002-----cierre-de-sesión) y [CU-001](project-documentation.md#cu-001--iniciar-sesión)): pantalla de login, cliente HTTP con renovación de tokens, sesión, rutas protegidas y cierre de sesión.

Quedan fuera conectar las demás pantallas a la API (siguen con datos ficticios), la gestión de usuarios (RF-003 a RF-006) y cambios al backend de autenticación.

## Punto de partida

| Presente en el repositorio                                                                                                               | Pendiente                                                                                                                                              |
| ---------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------ |
| API con `POST /api/auth/login`, `/refresh` y `/logout`, con pruebas. React 19 y Ant Design. Rutas manejadas con `location.hash`. | El acceso es un modal de demostración en `InventoryApp.tsx` que elige un usuario ficticio. No hay cliente HTTP, sesión, rutas protegidas ni proxy. |

## Decisiones de diseño para esta tarea

- **Dependencias:** solo se agrega `react-router`. El cliente HTTP es `fetch` con un wrapper propio (`apiFetch`), la sesión usa Context de React y el formulario usa `Form` de Ant Design.
- **Access token en memoria.** No se guarda en `localStorage` ni `sessionStorage`. El refresh token viaja en la cookie `HttpOnly` que pone la API.
- **`apiFetch`** agrega `Authorization: Bearer`. Ante un `401` (excepto en el login) renueva una vez y reintenta la petición. Las renovaciones simultáneas de una misma pestaña comparten una sola llamada.
- **Renovación:** envía el encabezado `X-CSRF-Protection` ([ADR-008](adr/ADR-008-proteccion-csrf-refresh.md)). Si responde `401`, se reintenta una vez tras una espera breve, porque otra pestaña pudo rotar el token ([sección 11](project-documentation.md#11-seguridad)). Si vuelve a fallar, se limpia la sesión y se muestra el login. Un `429` o un `500` no cierran la sesión.
- **Al cargar o recargar** se llama a `/refresh`, que devuelve el access token, el identificador, el nombre, el apellido y el rol.
- **Rutas:** `RequireAuth` muestra un indicador de carga mientras se recupera la sesión y envía al login si no la hay. El rol puede ocultar menús y bloquear rutas; la autorización real la hace la API. Las vistas actuales son un prototipo y su uso del rol puede cambiar.
- **Cierre de sesión:** llama a `/logout` y descarta el access token local.
- **Desarrollo:** proxy de Vite para `/api` hacia `https://localhost:7224`, de modo que la cookie `SameSite=Strict` viaje en el mismo origen.

## Reglas y convenciones

- Organización por funcionalidad y acción: `features/auth/login/` (`LoginPage`, `LoginForm`). Un componente pasa a `shared` cuando una segunda pantalla lo usa.
- El formulario valida usuario (obligatorio, máximo 50 caracteres) y contraseña (obligatoria, máximo 128), igual que la API.
- La API usa los roles `Administrator` y `Clerk`; la demo usa `Administrador` y `Vendedor`. Mientras las demás pantallas sigan con datos ficticios, se convierte entre ambos en un solo lugar.

## Criterios de aceptación

- Con credenciales válidas de un usuario activo se entra a la aplicación y se muestran su nombre y su rol.
- Con credenciales incorrectas o un usuario desactivado se muestra el mismo mensaje, sin indicar cuál dato falló.
- Mientras se envía el formulario, el botón muestra carga y no permite enviar dos veces. Un `429` o un error del servidor se informan sin perder lo escrito en el usuario.
- Sin sesión, cualquier ruta lleva al login.
- Al recargar la página con una sesión vigente, se sigue dentro.
- Cuando el access token vence, la petición se renueva y se completa sin que el usuario lo note.
- Cuando la sesión vence o se revoca, se vuelve al login.
- Al cerrar sesión no se puede regresar a las pantallas protegidas sin iniciar sesión de nuevo.
- Ningún token queda en `localStorage` ni `sessionStorage`.

## Por decidir

- Coordinar la renovación entre pestañas con `navigator.locks`. La sección 11 dice hoy que no habrá coordinación; adoptarlo requiere cambiarla.
- Avisar el cierre de sesión a las demás pestañas con `BroadcastChannel`.

## Cómo comprobar que está listo

1. `pnpm lint`, `pnpm build` y `pnpm test` terminan sin errores.
2. Hay pruebas de `apiFetch`: renovación única ante varios `401`, reintento de la petición y cierre de sesión cuando la renovación falla.
3. Con la API y la base locales, se verifica a mano cada criterio de aceptación.

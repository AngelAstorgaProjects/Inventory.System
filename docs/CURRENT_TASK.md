# Implementar la autenticación en el backend y la estructura base de la API

## Objetivo y alcance

Implementar el inicio de sesión, la renovación de tokens y el cierre de sesión ([RF-001](project-documentation.md#rf-001-----inicio-de-sesión), [RF-002](project-documentation.md#rf-002-----cierre-de-sesión) y [CU-001](project-documentation.md#cu-001--iniciar-sesión)) de punta a punta en el backend. La estructura base de la API se construye en esta misma tarea, solo con lo que la autenticación necesita: acceso a datos con Npgsql, inyección de dependencias, patrón Result, manejo de errores, configuración de JWT, rate limiting y el proyecto de pruebas. Los módulos siguientes reutilizan esa estructura.

Quedan fuera de esta tarea la autenticación en el frontend, la gestión de usuarios (RF-003 a RF-006) y la persistencia de la auditoría de negocio. El frontend se integra al implementar el catálogo de productos, empezando por el inicio de sesión, el cliente HTTP con renovación de tokens y la protección de rutas.

## Punto de partida

| Presente en el repositorio | Pendiente |
| --- | --- |
| Esquema completo con `users` y `user_sessions`. Proyectos `Api`, `Application`, `Domain` e `Infrastructure` con sus referencias. Enum `UserRole`. | `Program.cs` sigue siendo la plantilla. `AddInfrastructure` está comentado y `Application` no registra servicios. No hay controladores, contratos de repositorio ni proyecto de pruebas. |

## Decisiones de diseño para esta tarea

- **Inicio de sesión por `username`**, según CU-001. Las credenciales incorrectas y los usuarios desactivados devuelven el mismo `401` genérico, sin indicar cuál dato falló.
- **Hash de contraseñas** con BCrypt (`BCrypt.Net-Next`, `EnhancedHashPassword`, work factor 12), conforme a RNF-001.
- **Access token JWT** con vida de 15 minutos, configurable, y los claims `sub` (identificador del usuario) y `role` ([ADR-002](adr/ADR-002-autorizacion-mediante-claims.md)). El backend valida firma, emisor, audiencia y expiración.
- **Refresh token** opaco y aleatorio en una cookie `HttpOnly`, `Secure` y `SameSite=Strict`. En `user_sessions` solo se guarda su hash. La sesión dura 12 horas desde el inicio de sesión y la rotación no extiende ese límite ([ADR-001](adr/ADR-001-autenticacion-jwt-y-refresh-token.md), [ADR-007](adr/ADR-007-samesite-strict.md)).
- **Rotación atómica** con un solo `UPDATE` condicionado a que el hash anterior coincida, la sesión no esté revocada ni vencida y el usuario siga activo. Las operaciones de esta tarea se implementan como funciones SQL versionadas con Flyway (`get_user_by_username`, `create_user_session`, `rotate_user_session` y `revoke_user_session`), que los repositorios invocan con parámetros. `updated_at` lo asigna el trigger `trg_user_sessions_set_updated_at`, igual que en `users` y `products`.
- **Protección CSRF de la renovación** ([ADR-008](adr/ADR-008-proteccion-csrf-refresh.md)): se valida el encabezado `Origin` contra los orígenes configurados y se exige un encabezado propio que el navegador no envía automáticamente. Al terminar, el mecanismo concreto se documenta en el ADR y su estado cambia a `Accepted`.
- **Administrador inicial:** se crea directamente en la base de datos, con un hash generado con el mismo algoritmo que usa la API. La API no lo crea al iniciar.
- **Auditoría de inicios de sesión** mediante logs estructurados, sin contraseñas ni tokens. El esquema todavía no tiene una tabla de auditoría.

## Reglas y convenciones

- Seguir las dependencias entre capas de la [sección 9.3](project-documentation.md#93-dependencias-y-patrones). `Application` define los contratos de repositorio e `Infrastructure` los implementa con Npgsql y consultas parametrizadas.
- Los casos de uso devuelven un Result. La API lo traduce a HTTP según la [sección 13](project-documentation.md#13-manejo-de-errores), con `ProblemDetails`. Un middleware global registra las excepciones no esperadas y responde `500` con un identificador de seguimiento, sin exponer detalles internos (RNF-009).
- Rate limiting con ventana deslizante según [ADR-004](adr/ADR-004-rate-limiting-por-tipo-de-endpoint.md). Límites iniciales por minuto: inicio de sesión, 5 por IP; renovación, 10 por IP y 5 por refresh token; usuario autenticado, 300. Los rechazos devuelven `429` con `Retry-After`.
- CORS solo para el origen exacto del frontend en desarrollo, conforme a [ADR-006](adr/ADR-006-cors-y-origen-unico.md).
- El secreto de firma y la cadena de conexión se leen de la configuración o de variables de entorno, nunca de archivos versionados. `appsettings.json` y `appsettings.Development.json` no se versionan; se crean a partir de sus archivos `.example`. La API falla al iniciar si falta alguno de los dos valores.
- Agregar solo las dependencias necesarias: `Npgsql`, `Microsoft.AspNetCore.Authentication.JwtBearer`, `Microsoft.IdentityModel.JsonWebTokens`, `BCrypt.Net-Next`, las abstracciones de `Microsoft.Extensions` y las del proyecto de pruebas.

## Criterios de aceptación

- `POST /api/auth/login` con credenciales válidas de un usuario activo devuelve el access token, el identificador, el nombre y el rol del usuario. También crea una fila en `user_sessions` y envía la cookie de refresh.
- Las credenciales incorrectas y el usuario desactivado devuelven el mismo `401`, sin indicar el motivo.
- `POST /api/auth/refresh` con una cookie válida emite un access token y un refresh token nuevos, devuelve los mismos datos que el login (access token, identificador, nombre y rol del usuario), y el token anterior deja de funcionar. Se rechazan los tokens revocados, vencidos o ya rotados, los de usuarios desactivados y las solicitudes que no superan la validación CSRF.
- Ante dos renovaciones simultáneas con el mismo token, solo una tiene éxito.
- Una renovación rechazada responde `401` sin borrar la cookie, para no cerrar la sesión de otra pestaña que sí renovó ([sección 11](project-documentation.md#11-seguridad)).
- `POST /api/auth/logout` revoca la sesión actual y elimina la cookie. Las demás sesiones del usuario siguen funcionando.
- Al superar el límite de solicitudes se responde `429`.
- Una excepción no esperada devuelve `500` sin trazas ni detalles internos.

## Ventas previas a la relación con caja

Cuando se aplicó `V20261125030439587557__alter_sales_table_add_relation_with_cash_shifts.sql`, ningún ambiente tenía ventas registradas. Por eso la migración agrega `sales.cash_shift_id` como columna obligatoria sin asignar un turno a ventas anteriores. Se probó sobre una base con el esquema anterior: sin ventas, la actualización termina y conserva los datos existentes; con ventas, la migración falla y Flyway revierte el cambio sin perder datos.

## Cómo comprobar que está listo

1. `dotnet build` y `dotnet test` terminan sin errores. Las pruebas de integración corren contra una base PostgreSQL migrada con Flyway, igual que en CI.
2. Las pruebas unitarias cubren los casos de uso de inicio de sesión, renovación y cierre de sesión con repositorios de prueba. Las de integración cubren los criterios de aceptación a través de la API, incluidas las renovaciones concurrentes. La respuesta `500` sin detalles internos y la revisión de la base y los logs se comprueban a mano.
3. En la base, `user_sessions` guarda solo hashes y `revoked_at` cambia al cerrar sesión. En ningún log aparecen contraseñas, tokens ni secretos.
4. ADR-008 documenta el mecanismo CSRF implementado y su estado pasa a `Accepted`. La [sección 14](project-documentation.md#14-testing) describe qué cubren las pruebas.

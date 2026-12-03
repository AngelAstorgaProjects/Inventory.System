# ADR-008: Protección CSRF del endpoint de renovación

* **Estado:** Accepted
* **Fecha:** 2026-10-29
* **Autores:** Equipo del proyecto

## Contexto

El navegador envía automáticamente la cookie que contiene el refresh token. Por
ello, el endpoint de renovación requiere protección frente a solicitudes
cross-site. `SameSite=Strict` reduce la superficie de ataque, pero debe tratarse
como defensa adicional y no como única validación del endpoint.

## Decisión

`POST /api/auth/refresh` exige dos comprobaciones antes de leer la cookie:

* El encabezado `X-CSRF-Protection` debe estar presente. Su valor no se valida ni es secreto: un formulario de otro sitio no puede agregarlo, y una solicitud `fetch` de otro origen que lo incluya queda sujeta a CORS.
* El encabezado `Origin` debe coincidir con uno de los orígenes de `Auth:AllowedOrigins`. Una solicitud sin `Origin` se rechaza.

Si alguna falla, la API responde `403`, registra una advertencia y no rota el token. No se usa un token antiforgery. El refresh token sigue protegido en una cookie `HttpOnly`, `Secure` y `SameSite=Strict` conforme a ADR-001 y ADR-007.

El cierre de sesión no aplica estas comprobaciones: depende de `SameSite=Strict`, y su peor efecto es cerrar la sesión.

## Consecuencias

* El cliente debe enviar `X-CSRF-Protection` al renovar; no necesita solicitar un token previo.
* `Auth:AllowedOrigins` debe configurarse en cada ambiente, también en producción. Con la lista vacía se rechazan todas las renovaciones.
* La configuración de orígenes deberá coincidir con ADR-005 y ADR-006.

## Referencias

* [ADR-001: Autenticación con JWT y refresh token](ADR-001-autenticacion-jwt-y-refresh-token.md)
* [ADR-005: Despliegue bajo un origen](ADR-005-despliegue-bajo-un-origen.md)
* [ADR-006: CORS y origen único](ADR-006-cors-y-origen-unico.md)
* [ADR-007: SameSite y protección CSRF](ADR-007-samesite-strict.md)

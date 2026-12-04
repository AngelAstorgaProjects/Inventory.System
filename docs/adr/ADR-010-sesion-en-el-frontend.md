# ADR-010: Manejo de la sesión en el frontend

* **Estado:** Accepted
* **Fecha:** 2026-12-03
* **Autores:** Equipo del proyecto

## Contexto

La API entrega un access token JWT y un refresh token en una cookie `HttpOnly` ([ADR-001](ADR-001-autenticacion-jwt-y-refresh-token.md)). El frontend debe guardar el primero, recuperar la sesión al recargar y convivir con varias pestañas.

## Opciones consideradas

* **`localStorage`:** sobrevive a la recarga, pero cualquier script del sitio puede leer el token.
* **Memoria:** el token no queda almacenado; se pierde al recargar y se recupera con la cookie.
* **Backend for Frontend:** los tokens no llegan al navegador; cambia la arquitectura.

## Decisión

* El access token se guarda solo en memoria.
* Al cargar la aplicación se llama a `/api/auth/refresh`, que devuelve lo mismo que el login: access token, identificador, nombre, apellido y rol.
* Una renovación rechazada responde `401` **sin borrar la cookie**: la API no distingue un token inválido de uno que otra pestaña acaba de rotar. El cliente reintenta una vez tras una espera breve y, si vuelve a fallar, muestra el login.

## Consecuencias

* Cada pestaña y cada recarga hacen una renovación.
* Una cookie inválida permanece hasta vencer, reemplazarse o cerrar sesión; la API siempre la rechaza.
* La memoria no elimina el riesgo de XSS: un script activo puede hacer peticiones como el usuario.
* La API ya cumple esta decisión; el frontend está pendiente de implementar.

## Pendiente de decidir

Coordinar las pestañas con `navigator.locks` o avisar el cierre de sesión con `BroadcastChannel`. La [sección 11](../project-documentation.md#11-seguridad) establece hoy que no hay coordinación entre pestañas.

## Criterios para reconsiderar la decisión

Reevaluar el Backend for Frontend si aumenta la sensibilidad de los datos o el riesgo de XSS.

## Referencias

* [ADR-001: Autenticación con JWT y refresh token](ADR-001-autenticacion-jwt-y-refresh-token.md)
* [ADR-008: Protección CSRF del endpoint de renovación](ADR-008-proteccion-csrf-refresh.md)

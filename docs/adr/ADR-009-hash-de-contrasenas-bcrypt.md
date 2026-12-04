
# ADR-009: Hash de contraseñas con BCrypt

* **Estado:** Accepted
* **Fecha:** 2026-12-03
* **Autores:** Equipo del proyecto

## Contexto

Las contraseñas deben protegerse con un mecanismo de hashing diseñado para almacenarlas (RNF-001). El plan inicial de la autenticación proponía `PasswordHasher<T>` y la implementación usa BCrypt.

## Opciones consideradas

* **`PasswordHasher<T>` (PBKDF2):** mantenido por Microsoft.
* **BCrypt (`BCrypt.Net-Next`):** factor de costo configurable; es una dependencia de terceros.

## Decisión

Se usa BCrypt con `EnhancedHashPassword` y work factor 12.

Cuando el usuario no existe, el login verifica la contraseña contra un hash fijo con el mismo costo, para que el tiempo de respuesta no revele qué usuarios existen. Ese hash no es secreto y vive en el código.

## Justificación

Se eligió por familiaridad: era el único mecanismo que el equipo conocía al implementarlo, sin una comparación previa con `PasswordHasher<T>`. Se conserva porque cumple RNF-001, está probado y cambiarlo no aporta una mejora clara.

## Consecuencias

* Todo hash guardado, incluido el del administrador creado directamente en la base, debe generarse con el mismo algoritmo; uno de `BCrypt.HashPassword` o de `pgcrypto` no verifica.
* Si cambia el work factor, también debe regenerarse el hash fijo.
* Un hash fijo mal formado provoca un error en el login de usuarios inexistentes; las pruebas lo cubren.

## Referencias

* [RNF-001](../project-documentation.md#rnf-001-----protección-de-contraseñas)

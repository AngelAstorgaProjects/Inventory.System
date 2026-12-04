# ADR-017: Entidades con invariantes y contratos que comparten sus límites

* **Estado:** Accepted
* **Fecha:** 2026-12-04
* **Autores:** Equipo del proyecto

## Contexto

[ADR-003](ADR-003-validacion-por-capas-y-restricciones-bd.md) reparte la validación entre la API, el dominio y la base. Con productos hubo que decidir cómo se reparte en la práctica: si el servicio recibe la entidad o un modelo, si la entidad valida aunque la API ya valide, y cómo evitar que los límites se desincronicen. Mucha lógica vive en funciones SQL, así que el dominio es pequeño.

## Opciones consideradas

* **Sin entidad:** el servicio pasa un modelo al repositorio y valida solo la API. Las reglas quedan únicamente en el contrato HTTP.
* **Entidad con propiedades públicas:** cualquiera puede dejarla en un estado inválido.
* **Entidad que protege sus reglas** y se construye desde un comando de Application.

## Decisión

* Una entidad existe solo si un caso de uso de escritura tiene reglas que proteger, y lleva solo los campos de ese caso de uso. Las lecturas (listas y detalles) usan modelos de lectura, como `ProductListItem` y `ProductDetail`.
* La entidad valida en sus constructores y métodos `Set` y lanza `ArgumentException`. Sus propiedades tienen `private set`. Domain no usa `Result`, que pertenece a Application.
* El controlador convierte el contrato HTTP en un comando de Application (`SaveProductCommand`) con `ToCommand()`. El servicio construye la entidad y la pasa al repositorio. El controlador no conoce Domain.
* El contrato HTTP repite las reglas para responder `400` con mensajes por campo. Usa las constantes de la entidad (`Product.NameMaxLength`) para que los límites no se desincronicen. Los campos de tipo valor obligatorios llevan `JsonRequired`, porque `[Required]` no detecta un `decimal` o `bool` ausente.

## Consecuencias

* Un dato inválido recibe `400` en la API. Si llega a la entidad, es un error del programa y termina en `500`.
* Las reglas de la entidad se prueban sin base de datos ni API.
* Un límite nuevo se cambia en la entidad y en la migración de la tabla. El contrato lo toma de la constante.
* Los límites que no caben en un atributo, como un `decimal` en `[Range]`, se validan en `IValidatableObject`.

## Referencias

* [ADR-003](ADR-003-validacion-por-capas-y-restricciones-bd.md)

# ADR-021: Enums por nombre en el JSON de la API

* **Estado:** Accepted
* **Fecha:** 2026-12-04
* **Autores:** Equipo del proyecto

## Contexto

Usuarios es el primer módulo que envía y recibe un enum en el cuerpo JSON (`role`). Por defecto, `System.Text.Json` lo serializa como número (`0`, `1`), mientras que el inicio de sesión ya devuelve el rol como texto y el frontend declara `UserRole` con los nombres (`"Administrator"`, `"Clerk"`). Los parámetros de consulta, como `orderBy`, ya se enlazan por nombre.

## Opciones consideradas

* **Números:** obligan al frontend a mantener una tabla de equivalencias y hacen ilegibles las respuestas.
* **Convertidor por propiedad** (`[JsonConverter]`): habría que repetirlo en cada contrato y en los modelos de Application, que no deben depender del formato HTTP.
* **Convertidor global** `JsonStringEnumConverter` en `AddJsonOptions`.

## Decisión

La API registra `JsonStringEnumConverter(allowIntegerValues: false)` de forma global. Todos los enums viajan por su nombre, en la respuesta y en el cuerpo de la petición. Un número o un nombre desconocido en el cuerpo responde `400`.

Los contratos de petición siguen marcando los enums obligatorios con `JsonRequired`, como indica [ADR-017](ADR-017-entidades-con-invariantes-y-contratos.md), y con `EnumDataType` como segunda defensa.

## Consecuencias

* El frontend declara cada enum como `enum` de TypeScript con los mismos nombres que el de C#, en `shared/types/`.
* Renombrar un valor de un enum de C# rompe el contrato HTTP; se trata como un cambio de API.
* Los valores numéricos solo existen en la base (`SMALLINT`) y en el mapeo del repositorio.

## Referencias

* [ADR-017](ADR-017-entidades-con-invariantes-y-contratos.md)
* [ADR-018](ADR-018-llamadas-a-la-api-y-plantilla-de-listas.md)

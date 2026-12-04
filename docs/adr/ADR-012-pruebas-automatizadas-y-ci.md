# ADR-012: Pruebas automatizadas y su ejecución en CI

* **Estado:** Accepted
* **Fecha:** 2026-12-03
* **Autores:** Equipo del proyecto

## Contexto

Las reglas críticas necesitan pruebas repetibles (RNF-008). Parte de la lógica, como la rotación de tokens, vive en funciones SQL.

## Opciones consideradas

* **Solo pruebas con datos simulados:** rápidas, pero no ejercitan el SQL.
* **Unitarias más integración contra PostgreSQL:** cubren decisiones y funcionamiento real; requieren una base.
* **Testcontainers:** base desechable en local; requiere Docker.

## Decisión

* Un proyecto `Inventory.System.Tests` con xUnit, separado en `Unit/` e `Integration/`.
* Las unitarias sustituyen solo los repositorios.
* Las de integración levantan la API en memoria contra una base PostgreSQL migrada con Flyway (entorno `test`).
* `Backend CI` compila y ejecuta las pruebas en los pull requests a `develop` y `main`, con un PostgreSQL temporal.
* El despliegue de la base depende de que las migraciones se apliquen antes sobre una base vacía.

## Consecuencias

* Para ejecutar las de integración en local se necesita una base cuyo nombre termine en `_test`.
* Las migraciones nuevas deben aplicarse también a esa base.
* El despliegue no ejecuta las pruebas del backend ni detecta problemas con los datos de producción.

## Referencias

* [Sección 14: Testing](../project-documentation.md#14-testing)
* [Sección 16: CI/CD](../project-documentation.md#16-cicd)

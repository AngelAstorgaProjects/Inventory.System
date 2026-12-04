# ADR-013: Archivos de configuración sin versionar

* **Estado:** Accepted
* **Fecha:** 2026-12-03
* **Autores:** Equipo del proyecto

## Contexto

La API necesita la cadena de conexión, la clave de firma JWT y los orígenes permitidos, que cambian por ambiente. Los secretos no deben guardarse en el repositorio.

## Opciones consideradas

* **Versionar `appsettings.json` sin secretos:** es lo habitual en .NET y un clon nuevo ya tiene la configuración base.
* **No versionar ningún `appsettings` y publicar ejemplos:** evita subir valores locales por error; cada ambiente debe crear su configuración.

## Decisión

No se versionan `appsettings.json`, `appsettings.Development.json` ni `appsettings.Test.json`; cada uno tiene un archivo `.example`. En los demás ambientes los valores se definen con variables de entorno.

El ejemplo de desarrollo incluye una clave JWT de prueba. La clave está vacía en el ejemplo base, para que fuera de desarrollo la API no inicie sin una propia.

## Consecuencias

* Un clon nuevo debe copiar los ejemplos.
* Cada clave nueva debe agregarse también al ejemplo.
* Producción debe definir `Jwt__Issuer`, `Jwt__Audience`, `Jwt__SigningKey`, `ConnectionStrings__DefaultConnection` y `Auth__AllowedOrigins__0`. Sin el último, la API inicia, pero rechaza todas las renovaciones.

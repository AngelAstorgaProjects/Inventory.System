# ADR-026: Monitoreo con OpenTelemetry y Grafana

* **Estado:** Accepted
* **Fecha:** 2026-12-07
* **Autores:** Equipo del proyecto

## Contexto

El proyecto debe contar con monitoreo de software: registros, métricas y trazas. La API solo escribía registros con `ILogger` en la salida de la aplicación. No había forma de ver cuántas peticiones fallan, cuánto tardan ni qué consulta SQL las retrasa. [RNF-007](../project-documentation.md#rnf-007-----tiempo-de-respuesta) y [ADR-004](ADR-004-rate-limiting-por-tipo-de-endpoint.md) también necesitan métricas para definir y ajustar sus límites.

## Opciones consideradas

Para recolectar y enviar los datos:

* **Serilog y prometheus-net:** cubren registros y métricas por separado, pero no trazas.
* **Agente de un proveedor (Datadog, New Relic):** instrumenta mucho de forma automática, pero ata el código a su plataforma.
* **OpenTelemetry:** estándar abierto que cubre las tres señales. Aprovecha los `ILogger` existentes y lo que .NET y Npgsql ya emiten.

Para guardarlos y verlos:

* **Aspire Dashboard:** muy sencillo, pero guarda todo en memoria y no permite tableros propios.
* **Azure Application Insights:** buena integración con .NET, pero requiere una cuenta de Azure y cobra por volumen.
* **Grafana con Loki, Prometheus y Tempo:** código abierto, con tableros propios. Corre en local sin cuenta y también existe como servicio.

## Decisión

* La API usa OpenTelemetry y envía las tres señales por OTLP con el nombre de servicio `easysell-api`. La configuración está en `ObservabilityExtensions`.
* El destino se define con `OTEL_EXPORTER_OTLP_ENDPOINT`. Si está vacío, OpenTelemetry no se registra y la API funciona igual.
* Se recolectan las peticiones HTTP, el runtime de .NET y las operaciones de Npgsql. Las trazas enlazan cada petición con sus consultas SQL. Las fuentes de Npgsql se agregan por nombre, sin el paquete `Npgsql.OpenTelemetry`.
* La métrica de negocio `easysell.sales` cuenta los intentos de venta que llegan a `SaleService`, con la etiqueta `outcome`: `registered` o el código del error de negocio que la rechazó. Se registra después de la transacción, para no contar como registrada una venta revertida.
* Las etiquetas de las métricas solo llevan valores de un conjunto pequeño y fijo. No se usan usuarios, folios ni productos, porque cada valor distinto crea una serie nueva.
* En desarrollo se usa el contenedor `grafana/otel-lgtm`, con los puertos publicados solo en `127.0.0.1`. El tablero se versiona en `Inventory.System.Backend/monitoring/easysell-dashboard.json`.
* El entorno desplegado no envía telemetría por ahora.

## Consecuencias

* Cambiar de herramienta de monitoreo no requiere cambiar la instrumentación si la nueva acepta OTLP. Los tableros sí se rehacen.
* Si el destino no está disponible, la API sigue operando y se pueden perder los datos de ese periodo.
* Los contadores empiezan de cero cuando se reinicia la API. Sirven para vigilar el sistema; el total de ventas se consulta en el historial de ventas.
* Las peticiones rechazadas antes de llegar a `SaleService` (`400`, `401`, `403`, `429`) y las ventas que fallan con una excepción no aparecen en `easysell.sales`, pero sí en las métricas HTTP.
* Los cambios hechos al tablero en Grafana no llegan al repositorio hasta exportarlo de nuevo.
* Antes de enviar telemetría a un servicio externo hay que revisar qué datos salen ([RNF-009](../project-documentation.md#rnf-009-----protección-de-información-sensible)). Los registros de inicio de sesión fallido incluyen el nombre de usuario escrito, y las trazas incluyen el texto de las consultas y los datos de conexión sin la contraseña.
* El frontend no se monitorea y no hay alertas configuradas.

## Referencias

* [ADR-004](ADR-004-rate-limiting-por-tipo-de-endpoint.md)
* [ADR-013](ADR-013-configuracion-local-y-secretos.md)
* [ADR-024](ADR-024-venta-en-una-transaccion-y-folio-con-secuencia.md)
* [Configuración local del monitoreo](../../Inventory.System.Backend/README.md#monitoreo)

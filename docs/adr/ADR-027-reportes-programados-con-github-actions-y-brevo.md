# ADR-027: Reportes programados con GitHub Actions y Brevo

* **Estado:** Accepted
* **Fecha:** 2026-12-08
* **Autores:** Equipo del proyecto

## Contexto

[RF-021](../project-documentation.md#rf-021-----programar-reporte) pide generar reportes de forma automática. La API está en Render, que la suspende cuando no recibe tráfico, así que un temporizador dentro de ella no es confiable. También hace falta un servicio para enviar el Excel de movimientos por correo.

## Opciones consideradas

* **La API genera y envía durante la llamada de GitHub Actions:** reutiliza el reporte actual y el workflow falla si falla un envío. GitHub solo guarda la clave del endpoint. Hay que esperar a que Render despierte.
* **La API responde enseguida y trabaja en segundo plano:** la llamada es corta, pero GitHub no se entera de los fallos y un reinicio de Render pierde el trabajo.
* **GitHub Actions genera y envía sin la API:** no depende de Render, pero requiere un programa aparte, más minutos y más credenciales en GitHub.

## Decisión

Se usa la primera opción:

* El workflow [Scheduled reports](../../.github/workflows/scheduled-reports.yml) llama a `POST /api/report-schedules/run` cada día a las 09:00 UTC (03:00 en el centro de México). También se puede iniciar a mano. Hace hasta 3 intentos de 3 minutos, y solo repite si la API no responde o responde `502`, `503` o `504`.
* La API busca las programaciones activas con `next_run_at` vencida. Las frecuencias son diaria, semanal y mensual, con una sola programación por frecuencia. Cada reporte cubre periodos completos en la zona horaria de la programación.
* El Excel se envía por la API HTTP de Brevo, en un solo mensaje a todos los administradores activos.
* Cada reporte se intenta dos veces. Si falla, se guardan `last_failed_at` y `last_error`, y `next_run_at` no cambia, así que se intenta de nuevo en la siguiente ejecución. Si se omitieron días, se envía un solo reporte con todo lo pendiente.
* La fila queda bloqueada hasta terminar el envío. Otra ejecución simultánea la salta.
* El endpoint no usa sesión. Exige la clave en la cabecera `X-Report-Key`, la compara en tiempo constante y admite 10 peticiones por minuto por IP. Responde `500` si falló algún reporte, solo con la cantidad de enviados y fallidos.

### Configuración

Las claves se manejan según [ADR-013](ADR-013-configuracion-local-y-secretos.md).

| Dónde | Nombre | Valor |
| --- | --- | --- |
| Render, servicio de la API | `Brevo__ApiKey` | Clave de la API de Brevo (no la clave SMTP). |
| Render, servicio de la API | `Brevo__SenderEmail` | Remitente verificado en Brevo. |
| Render, servicio de la API | `Brevo__SenderName` | Nombre que verá quien recibe el correo. |
| Render, servicio de la API | `Reports__RunKey` | Clave aleatoria de 32 caracteres como mínimo. |
| GitHub Actions, *secret* del repositorio | `REPORTS_RUN_KEY` | El mismo valor que `Reports__RunKey`. |
| GitHub Actions, *variable* del repositorio | `REPORTS_API_URL` | URL de la API en Render, sin `/api` al final. |

Las tres variables de Brevo se definen juntas o se dejan vacías. Con solo algunas, o con una `Reports__RunKey` más corta, la API no inicia. Sin Brevo, cada envío queda como fallo. Sin `Reports__RunKey`, el endpoint rechaza todas las llamadas.

## Consecuencias

* El cron solo corre desde la rama por defecto, `main`, y GitHub puede retrasarlo.
* Si el correo sale y después falla la base, el reporte puede repetirse. Se prefiere a perderlo.
* Todos los administradores que reciben el mensaje ven las direcciones de los demás.
* Un periodo con más de 50,000 movimientos falla en cada ejecución. El administrador debe desactivar y reactivar la programación, y descargar a mano los periodos que falten.
* No se guarda un historial de envíos, solo el último fallo.
* Para cambiar la clave del endpoint hay que actualizarla en Render y en GitHub.

## Referencias

* [ADR-004](ADR-004-rate-limiting-por-tipo-de-endpoint.md)
* [ADR-013](ADR-013-configuracion-local-y-secretos.md)
* [CU-005](../project-documentation.md#cu-005--programar-reporte)

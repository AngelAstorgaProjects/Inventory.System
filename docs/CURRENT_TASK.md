# Reportes programados de movimientos

**Estado:** código y pruebas automatizadas listos el 2026-12-08. Falta:

- Comprobar la pantalla en escritorio y celular, y que un cajero no la vea.
- Probar el script del workflow con la API local.
- Configurar los servicios y comprobar un correo real ([pasos del dueño](#lo-que-debe-hacer-el-dueño-del-repositorio)).

## Objetivo y alcance

Enviar por correo, sin que nadie lo pida, el Excel de movimientos de inventario a todos los administradores. El administrador decide con qué frecuencia. Cubre [RF-021](project-documentation.md#3-requerimientos-funcionales) y CU-005.

Quedan fuera:

- Reportes de ventas y del corte del día.
- Elegir el día, la hora o los destinatarios.
- Filtrar el reporte por tipo de movimiento o por producto. `parameters` queda vacío.
- Guardar los archivos enviados o un historial de ejecuciones.
- Borrar programaciones: se desactivan.

## Punto de partida

| Presente antes de empezar | Agregado en esta tarea |
| --- | --- |
| Excel de movimientos (`ExportStockMovementsAsync`), con límite de 50,000 filas. Tabla `report_schedules`. | Migración de `report_schedules`, funciones SQL, API y pantalla de programaciones, ejecución, envío con Brevo, workflow y pruebas. |

## Enfoques considerados

| Enfoque | Ventaja | Desventaja |
| --- | --- | --- |
| **A. La API genera y envía durante la llamada de GitHub Actions (elegido)** | Reutiliza el reporte actual y el workflow falla si falla el envío. GitHub solo guarda el secreto del endpoint. | Hay que esperar a que Render despierte. |
| B. La API responde enseguida y trabaja en segundo plano | Llamada corta. | GitHub no se entera de los fallos y un reinicio de Render pierde el trabajo. |
| C. GitHub Actions genera y envía sin la API | No depende de Render. | Programa aparte, más minutos y más credenciales en GitHub. |

## Decisiones acordadas

- **Frecuencias:** cada reporte cubre periodos completos, en la zona horaria de la programación.

| Frecuencia | Cuándo toca | Qué cubre | `cron_expression` |
| --- | --- | --- | --- |
| Diaria | Cada día | Ayer | `0 0 * * *` |
| Semanal | Lunes | De lunes a domingo de la semana anterior | `0 0 * * 1` |
| Mensual | Día 1 | El mes anterior | `0 0 1 * *` |

- **Disparo:** un workflow llama a la API una vez al día, de madrugada. No sabe qué reportes existen: la API busca las programaciones activas con `next_run_at` vencida. Si no hay ninguna, responde bien y no envía nada.
- **Destinatarios:** los administradores activos en el momento del envío.
- **Fallos:** la API intenta cada reporte dos veces. Si falla la segunda, guarda el fallo y no mueve `next_run_at`, así que se intenta de nuevo al día siguiente. Un envío correcto borra el fallo anterior.
- **Días omitidos:** se envía un solo reporte, desde el inicio del primer periodo pendiente hasta el final del último periodo completo.
- **Duplicados:** la fila se bloquea mientras se procesa, y otra ejecución simultánea la salta. Si el correo sale y después falla la base, el reporte puede repetirse; se prefiere a perderlo.
- **Sin movimientos:** el correo se envía y lo dice.
- **Pantalla:** tiene su propia entrada en el menú, "Configuración de reportes". La exportación manual a Excel sigue en Movimientos.
- **Servicios:** GitHub Actions en un repositorio privado y Brevo.

## Decisiones propuestas

Las tomé al escribir el diseño y se pueden corregir:

- **Una programación por frecuencia:** sin filtros, dos programaciones diarias enviarían el mismo correo. La base lo impide con una restricción única sobre `report_type` y `cron_expression`, incluida en la migración, y la API responde `409`.
- **Sin biblioteca de cron:** la API recibe la frecuencia por nombre, la guarda como una de las tres expresiones y calcula las fechas con ella.
- **Editar o reactivar** calcula `next_run_at` desde ese momento y borra el fallo. No se envía lo ocurrido mientras estuvo desactivada.
- **Reporte demasiado grande:** más de 50,000 filas cuenta como fallo. Para salir de él, el administrador desactiva y reactiva la programación, y descarga a mano los periodos que falten.
- **Contenido de la pantalla:** lista frecuencia, próxima ejecución, estado y último fallo, y permite crear, editar, activar y desactivar. El tipo de reporte se muestra como "Movimientos", porque es el único. La zona horaria es la del navegador.
- **Permisos:** las programaciones son solo para el administrador. El cajero no ve la entrada en el menú.
- **Endpoint de ejecución:** `POST /api/report-schedules/run`, sin sesión de usuario. Exige un secreto en una cabecera, comparado en tiempo constante, y tiene límite de peticiones. Sin secreto configurado rechaza todas las llamadas. Responde con error si falló algún reporte, sin incluir datos del negocio.
- **Correo:** un mensaje a todos los administradores, con el periodo en el asunto y el Excel adjunto. Se envía por la API HTTP de Brevo. `last_error` guarda un mensaje entendible, sin claves ni correos.
- **Configuración:** la clave de Brevo, el remitente y el secreto se manejan según [ADR-013](adr/ADR-013-configuracion-local-y-secretos.md). Sin Brevo configurado, la API arranca y cada envío queda como fallo.
- **Workflow:** corre a las 09:00 UTC (03:00 en el centro de México), espera hasta 3 minutos por intento y reintenta si la API no responde. También se puede lanzar a mano.

## Criterios de aceptación

- El administrador crea, consulta, edita, activa y desactiva programaciones. Un cajero recibe `403`.
- Al vencer una programación, los administradores activos reciben el Excel del periodo correcto; los cajeros y los usuarios inactivos, no.
- Los movimientos cerca de la medianoche entran en el periodo local correcto.
- Llamar dos veces al endpoint el mismo día no repite un envío correcto.
- Después de varios días sin ejecuciones llega un solo reporte, sin huecos.
- Si Brevo falla dos veces, se guarda el fallo, el workflow termina con error y el reporte se envía en la siguiente ejecución correcta.
- El fallo de una programación no impide enviar las demás.
- Sin el secreto correcto, el endpoint responde `401` y no envía nada.

## Cómo comprobar que está listo

1. Las migraciones y funciones se aplican sobre una base vacía y sobre la actual.
2. Hay pruebas unitarias de los periodos y las fechas, pruebas de integración de los criterios anteriores con un envío de correo falso, y pruebas del frontend para las llamadas a la API.
3. `dotnet test`, `pnpm lint`, `pnpm test` y `pnpm build` terminan sin errores.
4. Con Brevo configurado, una ejecución manual del workflow entrega un correo real.
5. Se agrega el ADR-027 y se actualizan RF-021, el [plan de implementación](IMPLEMENTATION_PLAN.md) y los listados de pruebas de `docs/testing`.

## Lo que debe hacer el dueño del repositorio

- Crear la cuenta de Brevo, verificar el remitente y generar la clave.
- Guardar las variables y los secretos en Render y en GitHub, según la tabla del [ADR-027](adr/ADR-027-reportes-programados-con-github-actions-y-brevo.md#configuración).
- Hacer privado el repositorio y comprobar que Render conserva el acceso.
- Llevar los cambios a `main`: el cron solo corre desde ahí, y la migración llega a Neon con ese push.

# Ventas sin conexión

**Estado:** código y pruebas automatizadas listos el 2026-12-08. El diseño está en [la especificación](superpowers/specs/2026-12-08-offline-sales-design.md) y las decisiones en el [ADR-028](adr/ADR-028-ventas-sin-conexion.md).

Lo que debe hacer el dueño:

- Publicar juntas la base y la API, con la caja sin uso, y recargar las pestañas abiertas.
- En un Android y en un iPhone con la aplicación instalada: abrir sin red, escanear, vender, cerrar y reabrir, recuperar la red y actualizar a una versión nueva.

# Teléfono como lector de códigos

**Estado:** código y pruebas automatizadas listos el 2026-12-08. El diseño está en [la especificación](superpowers/specs/2026-12-08-phone-scanner-design.md) y las decisiones en el [ADR-029](adr/ADR-029-telefono-como-lector-con-sse.md).

Lo que debe hacer el dueño:

- En el sitio estático de Render, definir `VITE_SCANS_ORIGIN=https://inventory-system-w83p.onrender.com`, porque su proxy retiene los códigos. Desplegar primero la API y después el frontend, y comprobar que los códigos llegan al momento.
- En un Android y en un iPhone:
  - Escanear varios productos, repetir uno y cobrar en la computadora.
  - Dejar un código quieto frente a la cámara: se agrega una sola vez.
  - Cerrar Ventas y escanear: el teléfono avisa.
  - Bloquear y desbloquear el teléfono: la cámara vuelve a leer.
  - Dejar Ventas abierta más de 16 minutos y escanear: el código llega.

# Plan de implementación de EasySell

## 1. Completar el esquema

Completado. Las migraciones crean todas las tablas, relaciones, restricciones e índices previstos en el [modelo de datos](project-documentation.md#8-modelo-de-datos). La instalación limpia y la actualización desde el esquema anterior se verificaron, y PostgreSQL rechaza los casos inválidos definidos en los criterios de aceptación.

## 2. Implementar los módulos de punta a punta

Para cada módulo, seguir esta secuencia:

1. **PostgreSQL.** Identificar las operaciones que requieren funciones SQL. Definir sus parámetros, resultados y límites transaccionales. Versionar las funciones con Flyway y verificar su comportamiento con datos válidos e inválidos.
2. **Backend.** Implementar los casos de uso, el acceso a datos con Npgsql y los endpoints de la API. Probar validación, permisos y persistencia. Para ventas, comprobar que un fallo en cualquier paso revierta la operación completa.
3. **Frontend.** Conectar las pantallas de React con la API y manejar los errores que puedan aparecer durante las consultas y el guardado. Verificar con los criterios de aceptación del requerimiento usando datos persistidos.

La estructura de cada capa se construye con el primer módulo que la necesita, no por adelantado. La estructura base de la API se construye con la autenticación. La del frontend empieza con la autenticación (cliente HTTP, manejo de sesión y protección de rutas); los componentes reutilizables se extraen cuando una segunda pantalla los necesita.

| Orden | Módulo | Alcance de la etapa | Dependencia que se verifica |
| ----- | ------ | ------------------- | --------------------------- |
| 1 | Autenticación | De punta a punta. Primero el backend, junto con la estructura base de la API, y después el frontend: inicio de sesión, renovación de tokens y rutas protegidas. | Identificar al usuario responsable y aplicar los permisos. |
| 2 | Productos | De punta a punta. | Disponer de productos para inventario y ventas, consumidos desde una sesión autenticada. |
| 3 | Usuarios | De punta a punta. | Registrar a los encargados que operarán caja y ventas. |
| 4 | Inventario | De punta a punta. | Registrar existencias y movimientos que participan en la venta. |
| 5 | Caja | De punta a punta. | Abrir un turno para registrar ventas. El corte y cierre con ventas reales se verifican después de integrar Ventas. |
| 6 | Ventas | De punta a punta, también sin conexión ([ADR-028](adr/ADR-028-ventas-sin-conexion.md)). El teléfono puede ser el lector de la computadora ([ADR-029](adr/ADR-029-telefono-como-lector-con-sse.md)). Falta comprobar ambas cosas en un Android y un iPhone. | Validar turno y existencias, guardar venta y partidas, y registrar movimientos en una transacción. |
| 7 | Reportes | Reporte de movimientos en Excel y su envío programado por correo (RF-021, [ADR-027](adr/ADR-027-reportes-programados-con-github-actions-y-brevo.md)), de punta a punta. Falta comprobar un envío real con Brevo. | Consultar los datos persistidos por los módulos que alimentan cada reporte. |
| 8 | Discrepancias | De punta a punta (RF-025). | Comparar el conteo con las existencias y consultar los movimientos persistidos por Inventario y Ventas. |
| 9 | Inicio | De punta a punta (RF-026), solo para el administrador. | Resumir los datos persistidos por Ventas, Productos y Caja. |

El orden puede ajustarse a las dependencias de cada caso de uso o a cambios de prioridad.

### Discrepancias

El requerimiento es [RF-025](project-documentation.md#3-requerimientos-funcionales): el administrador guarda un conteo físico, el sistema lo compara con las existencias registradas y muestra los movimientos de los productos que no coinciden.

Los conteos se guardan en `stock_counts` y sus partidas en `stock_count_items` ([modelo de datos](project-documentation.md#conteos-físicos)). La corrección de existencias reutiliza el ajuste de RF-013.

Las diferencias de arqueo quedan fuera de este módulo: ya se calculan al cerrar el turno (RF-023) y se consultan en el historial de Caja.

La API es `/api/stock-counts` y la pantalla ya la usa en lugar de los datos de la demo.

Pendiente para después: el conteo exige que no haya turnos de caja abiertos al iniciarlo y al guardarlo, pero las existencias todavía pueden cambiar entre ambos momentos y producir una diferencia falsa en dos casos:

- Se registra una entrada o un ajuste mientras se cuenta.
- Se abre un turno, se vende y se cierra antes de guardar el conteo.

## 3. Checks obligatorios en GitHub (cuando se necesiten)

Al exigir checks para el merge, ajustar antes los workflows que filtran por `paths`: si un workflow no se dispara, su check obligatorio queda en espera y bloquea el pull request. Quitar `paths`, dejar que el workflow corra siempre y omitir con `if:` los jobs que no apliquen, según un primer job que detecte los archivos cambiados.

## 4. Integraciones externas opcionales

Son posibilidades, no compromisos. Ninguna bloquea los módulos anteriores. Antes de adoptar una se revisan su costo, límites y condiciones vigentes, y la decisión se registra como ADR. Las claves se manejan según [ADR-013](adr/ADR-013-configuracion-local-y-secretos.md).

| Integración | Para qué serviría | Módulo | Qué implica |
| ----------- | ----------------- | ------ | ----------- |
| Open Food Facts | Sugerir nombre e imagen al registrar un producto por su código de barras. | Productos | El usuario confirma los datos sugeridos. Si el producto no aparece o el servicio falla, el registro manual sigue igual. |
| Brevo | Enviar por correo el corte del día. Ya se usa para los reportes programados ([ADR-027](adr/ADR-027-reportes-programados-con-github-actions-y-brevo.md)). | Reportes | Definir el contenido y cuándo se envía. |
| Facturapi o Facturama | Emitir facturas CFDI. | Ventas | Ampliar el alcance: datos fiscales del cliente y de los productos, e impuestos. |
| Mercado Pago Point o Clip | Cobrar con tarjeta. | Ventas y Caja | Ampliar el alcance: la base solo admite efectivo, y el corte y el arqueo tendrían que separar los métodos de pago. |
| Telegram Bot API o WhatsApp Cloud API | Enviar alertas de productos agotados y el corte del día como alternativa al push ([ADR-025](adr/ADR-025-notificaciones-push-de-productos-agotados.md)). | Notificaciones | Vincular la cuenta de cada administrador. |
| Sentry | Registrar errores de la API y del frontend. | Transversal | No enviar información sensible ([RNF-009](project-documentation.md#rnf-009-----protección-de-información-sensible)). |

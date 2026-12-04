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
| 6 | Ventas | De punta a punta. | Validar turno y existencias, guardar venta y partidas, y registrar movimientos en una transacción. |
| 7 | Reportes | De punta a punta. | Consultar los datos persistidos por los módulos que alimentan cada reporte. |

El orden puede ajustarse a las dependencias de cada caso de uso o a cambios de prioridad.

## 3. Checks obligatorios en GitHub (cuando se necesiten)

Al exigir checks para el merge, ajustar antes los workflows que filtran por `paths`: si un workflow no se dispara, su check obligatorio queda en espera y bloquea el pull request. Quitar `paths`, dejar que el workflow corra siempre y omitir con `if:` los jobs que no apliquen, según un primer job que detecte los archivos cambiados.

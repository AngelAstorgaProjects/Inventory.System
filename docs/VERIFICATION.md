# Informe de verificación

| Dato | Valor |
| --- | --- |
| Fecha | 2026-12-08 |
| Versión | Commit `780d597`. Las correcciones de INC-011 (`9d767e8`) e INC-012 (`b749e43`) son posteriores |
| Entorno local | Windows 11, .NET SDK 10.0.401, Node.js 26.5.0, pnpm 11.20.0, PostgreSQL con la base `inventory_system_test` |
| Otros entornos | GitHub Actions (Ubuntu, PostgreSQL 18) y despliegue de prueba en Render |
| Ejecución | Claude Code, a petición del dueño del repositorio |

## Conclusión

**La verificación no está cerrada.** Todas las pruebas automatizadas del repositorio se aprobaron en Debug y en Release, pero en el despliegue de prueba **fallaron cuatro casos manuales por el mismo defecto** ([INC-011](#inc-011-los-campos-numéricos-cambian-los-valores-inválidos)). Está corregido y comprobado en local, sin desplegar. También faltan cinco casos manuales, la evidencia del respaldo diario y las comprobaciones de la [lista de pendientes](#pendientes-para-cerrar-la-verificación).

| Grupo | Aprobados | Fallidos | Pendientes | Total |
| --- | ---: | ---: | ---: | ---: |
| Requerimientos funcionales | 18 | 4 | 4 | 26 |
| Requerimientos no funcionales | 8 | 0 | 1 | 9 |
| Casos funcionales manuales (CP) | 12 | 4 | 5 | 21 |

**Estados:**

- **Aprobado:** se ejecutó y el resultado coincide por completo con el esperado.
- **Fallido:** se ejecutó y al menos un resultado no coincide.
- **Pendiente:** falta ejecutar al menos una comprobación. Lo ya ejecutado se aprobó.

Las pruebas automatizadas comprueban la API y la lógica del frontend, pero no abren las pantallas: eso lo cubren los CP. Si un CP falla, también falla su requerimiento, aunque la API responda bien.

## Pruebas en Debug y Release

| Comprobación | Esperado | Debug | Release | Evidencia |
| --- | --- | --- | --- | --- |
| Compilación del backend | Sin errores | Aprobada | Aprobada | [Resultados](verification/backend-tests.txt) |
| Pruebas unitarias del backend | 284 casos sin fallos | Aprobada: 284 de 284 | Aprobada: 284 de 284 | [Resultados](verification/backend-tests.txt) |
| Pruebas de integración | 322 casos sin fallos | Aprobada: 322 de 322 | Aprobada: 322 de 322 | [Resultados](verification/backend-tests.txt) |
| Error `500` sin información interna | Mensaje genérico y `traceId` | Aprobada | Aprobada | [Punto 1](verification/manual-checks.txt) |
| OpenAPI solo en desarrollo | `200` en Development y `404` en Production | Aprobada | Aprobada | [Punto 1](verification/manual-checks.txt) |
| Token anterior de un usuario desactivado o degradado | Se rechaza de inmediato | **Fallida:** 0 de 2. Riesgo aceptado (INC-009) | **Fallida:** 0 de 2. Riesgo aceptado (INC-009) | [Punto 3](verification/manual-checks.txt) |
| Compilación del frontend | Sin errores | Aprobada (modo `development`) | Aprobada (`pnpm build`) | [Punto 6](verification/manual-checks.txt) |

El lint y las 147 pruebas del frontend también se aprobaron, y ambos builds se repitieron, con las correcciones de INC-011 e INC-012. Se ejecutan sobre el código fuente, así que no dependen de la configuración ([resultados](verification/frontend-tests.txt)).

**En GitHub Actions**, siempre en Release:

| Workflow | Resultado | Ejecución |
| --- | --- | --- |
| Backend CI | Aprobada: 606 de 606 | [48111051898](https://github.com/AngelAstorgaProjects/Inventory.System/actions/runs/48111051898) |
| Frontend build | Aprobada: 146 de 146, sin las correcciones de INC-011 e INC-012 | [48112472468](https://github.com/AngelAstorgaProjects/Inventory.System/actions/runs/48112472468) |
| Database CI | Aprobada | [48082055183](https://github.com/AngelAstorgaProjects/Inventory.System/actions/runs/48082055183) |
| Scheduled reports | Pendiente: nunca se ha ejecutado | — |

### Cómo repetirlas

Con la base de pruebas preparada como indica el [README del backend](../Inventory.System.Backend/README.md#pruebas):

```powershell
# Desde Inventory.System.Backend
dotnet test .\Inventory.System.Tests -c Debug
dotnet test .\Inventory.System.Tests -c Release

# Desde Inventory.System.Frontend
pnpm lint
pnpm test
pnpm build
```

## Criterios de aceptación

Los criterios completos están en los [requerimientos](project-documentation.md#3-requerimientos-funcionales). Cada prueba citada se describe en [pruebas de integración](testing/integration-tests.md) o [pruebas unitarias](testing/unit-tests.md).

### Funcionales

| Requerimiento | Estado | Pruebas principales | Qué falla o falta |
| --- | --- | --- | --- |
| RF-001 Inicio de sesión | Aprobado | `LoginTests`, `AuthServiceTests`, `authApi.test.mjs` | — |
| RF-002 Cierre de sesión | Aprobado | `Logout_RevokesOnlyTheCurrentSession`, `authApi.test.mjs` | — |
| RF-003 Registrar usuario | Aprobado | `UsersTests.Create_*` | — |
| RF-004 Consultar usuarios | Aprobado | `UsersTests.List_*`, `UserServiceTests.GetById_*` | — |
| RF-005 Editar usuario | Aprobado | `UsersTests.Update_*` | — |
| RF-006 Cambiar estado de usuario | Aprobado | `Deactivate_BlocksLoginAndRefresh_AndReactivateAllowsLoginAgain`; su historial no cambió al desactivarlo ([resultado](verification/restore-test.txt)) | El criterio cambió el 2026-12-08 para aceptar INC-009. |
| RF-007 Registrar producto | Aprobado | `ProductsTests.Create_*` | — |
| RF-008 Editar producto | Pendiente | `ProductsTests.Update_*`, `Register_KeepsThePriceOfTheSale_WhenTheProductPriceChangesLater` | Comprobar que editar no altera los movimientos. |
| RF-009 Consultar productos | Aprobado | `ProductsTests.List_*` | — |
| RF-010 Detalle de producto | Aprobado | `ProductsTests.GetById_*` | — |
| RF-011 Cambiar estado de producto | Pendiente | `ProductsTests.SetStatus_*`, `List_ShowsMovementsOfInactiveProducts` | En pantalla, un producto reactivado se vendió ([captura](verification/screenshots/rf-011-venta-reactivado.jpg)). Falta comprobar que sus ventas anteriores no cambian. |
| RF-012 Entrada de inventario | **Fallido** | `InventoryTests.Entry_*` | CP-005: la pantalla registra 1 unidad al escribir una cantidad inválida (INC-011). Corregido, sin desplegar. |
| RF-013 Ajustar existencias | **Fallido** | `InventoryTests.Adjust_*` | CP-008: la pantalla guarda 0 al escribir una cantidad negativa (INC-011). Corregido, sin desplegar. |
| RF-014 Consultar existencias | Aprobado | `ProductsTests.GetById_AsClerk_ReturnsDetail`, `ProductsTests.List_*` | — |
| RF-015 Historial de movimientos | Aprobado | `InventoryTests.List_*` | — |
| RF-016 Detalle de movimiento | Aprobado | `Entry_OfOneProduct_AddsTheQuantity_AndRecordsTheMovement`, `Detail_ShowsItemsAndTheMovementsTheyGenerated_AndTheMovementLinksBack` | — |
| RF-017 Registrar venta | **Fallido** | `SalesTests`, `OfflineSalesTests`, `ScansTests`, `offline.test.mjs`, `scans.test.mjs` | CP-012: la pantalla cambia la cantidad 0 por 1 (INC-011). Corregido, sin desplegar. Además, falta probar la venta sin conexión y el lector en Android y iPhone. |
| RF-018 Historial de ventas | Aprobado | `SalesTests.List_*` | — |
| RF-019 Detalle de venta | Aprobado | `SalesTests.Detail_*` | — |
| RF-020 Generar reporte | Aprobado | `Export_HasEveryMovementOfThePeriod_WithTheSaleDataAndLocalDates`, `InventoryServiceTests.Export_*` | — |
| RF-021 Programar reporte | Pendiente | `ReportSchedulesTests`, `ReportCalendarTests`, `ReportRunServiceTests` | Configurar Brevo y recibir un correo real. Las pruebas usan un envío simulado. |
| RF-022 Corte de caja | Aprobado | `CashTests.Cut_*`, `CutAndClosing_IncludeTheSalesRegisteredThroughTheApi` | — |
| RF-023 Cierre de caja | Aprobado | `CashTests.Close_*`, `Offline_InAClosedShift_IsLate_AndCountsInItsExpectedCash`, `offline.test.mjs` | — |
| RF-024 Abrir turno | **Fallido** | `CashTests.Open_*`, `Register_WithoutAnOpenShift_Returns409_AndSavesNothing` | CP-021: un monto negativo abre el turno con $0.00 (INC-011). Corregido, sin desplegar. |
| RF-025 Conteo y discrepancias | Pendiente | `StockCountsTests`, `stockCounts.test.mjs` | En pantalla se comprobaron el aviso con la [caja abierta](verification/screenshots/rf-025-caja-abierta.jpg) y el mensaje cuando [todo coincide](verification/screenshots/rf-025-todo-cuadra.jpg). Falta repetir en Render una cantidad negativa, que tenía el mismo defecto (INC-011). |
| RF-026 Resumen del negocio | Aprobado | `DashboardTests`, `CashTests.Open_WithZeroBalance_AsClerk_IsTheOpenShift` | — |

### No funcionales

| Requerimiento | Estado | Resultado obtenido |
| --- | --- | --- |
| RNF-001 Contraseñas | Aprobado | Solo se guarda el hash (`Create_WithFreeData_ReturnsNewIdAndStoresOnlyTheHash`). |
| RNF-002 Control de acceso | Aprobado | `401` y `403` funcionan en todos los módulos. El requisito cambió el 2026-12-08 para aceptar que un cambio de rol o de estado tarde hasta 15 minutos (INC-009). |
| RNF-003 HTTPS | Aprobado | El despliegue de prueba redirige HTTP a HTTPS. Debe repetirse en el servidor definitivo. |
| RNF-004 Atomicidad | Aprobado | `Register_WhenAStepFailsAfterTheFirstWrites_RollsBackEverything` y su equivalente en entradas. |
| RNF-005 Concurrencia | Aprobado | Ocho ventas simultáneas con cinco unidades: se registran cinco y se rechazan tres. |
| RNF-006 Respaldo | Pendiente | La copia y la restauración se aprobaron. El dueño confirmó que la copia diaria ya se creó; falta adjuntar la primera copia generada ([detalle](#respaldo-y-rendimiento)). |
| RNF-007 Rendimiento | Aprobado | Las cuatro operaciones cumplen en local, en Release. Debe repetirse en el servidor definitivo ([detalle](#respaldo-y-rendimiento)). |
| RNF-008 Pruebas automatizadas | Aprobado | Están cubiertos todos los temas mínimos y se repiten en CI sin cambios manuales. |
| RNF-009 Información sensible | Aprobado | El `500` no muestra detalles internos, y el log de esa prueba no contiene contraseñas ni claves. |

## Respaldo y rendimiento

Se ejecutaron el 2026-12-08 en una computadora con AMD Ryzen AI 7 350 y PostgreSQL 18.4, en bases temporales. Los scripts se agregaron después del commit `780d597`; el código de la API es el mismo.

### Respaldo (RNF-006)

| Comprobación | Resultado esperado | Resultado obtenido | Estado |
| --- | --- | --- | --- |
| Restaurar una copia con datos en todas las tablas: 5,000 productos, 50,023 movimientos, 21 ventas, un turno cerrado y uno abierto, un conteo y una programación | Base idéntica a la original | Coinciden las filas, el contenido, las secuencias, las funciones, los índices, las restricciones y los triggers ([resultado](verification/restore-test.txt)) | Aprobada |
| Borrar la base original, recuperarla con los pasos del README y conectar la API | La API muestra los mismos datos y permite vender | Ventas, turnos, cortes, conteo y programación iguales; la venta siguiente continuó el folio (`V-00000022`) | Aprobada |
| Alterar un producto de la copia restaurada | La prueba lo detecta | Terminó con error y señaló la tabla `products` | Aprobada |
| Borrar copias antiguas | Solo se borran las de más de 30 días | Borró la de 40 días y conservó la de 20 | Aprobada |
| Copia fallida | Termina con error y no borra las anteriores | Código 1 y copias intactas | Aprobada |
| Copia diaria programada, guardada fuera del servidor | Se genera cada día | Creada, según confirmó el dueño el 2026-12-08. Sin evidencia de una copia generada | Pendiente |

La copia y la restauración tardaron cerca de un segundo cada una. Los datos de ventas, caja y conteos se crearon a través de la API en Release.

**Servidor definitivo:** el dueño informó el 2026-12-08 que todo corrió ahí. Este informe no incluye las salidas de esa ejecución, así que los resultados de arriba son solo los locales.

### Rendimiento (RNF-007)

Cinco usuarios a la vez durante un minuto, con los límites de peticiones de la API activos. Los inicios de sesión se midieron justo antes, también de cinco en cinco.

| Operación | Peticiones | Máximo permitido | 95 % respondió en | La más lenta | Estado |
| --- | ---: | ---: | ---: | ---: | --- |
| Iniciar sesión | 40 | 2,000 ms | 1,028 ms | 1,034 ms | Aprobada |
| Buscar o listar productos | 549 | 1,000 ms | 24 ms | 77 ms | Aprobada |
| Registrar una venta | 549 | 1,000 ms | 39 ms | 252 ms | Aprobada |
| Exportar 50,000 movimientos | 5 | 10,000 ms | 4,827 ms | 4,827 ms | Aprobada |

No falló ninguna petición ([resultado](verification/performance-test.txt)). La API, la base y la prueba corrieron en la misma computadora, así que los tiempos no incluyen la red. Con solo cinco exportaciones, el valor del 95 % es el de la más lenta.

## Casos de prueba funcionales

Los datos de cada caso están en el [plan de pruebas](project-documentation.md#end-to-end-tests). Claude Code los ejecutó el 2026-12-08 en el [despliegue de prueba](https://inventory-system-frontend-fasa.onrender.com), con la sesión del administrador de prueba y Chrome en Windows. Las comprobaciones «en local» usaron el código corregido, la API en Release y una base temporal.

**Datos creados en Render:** los productos PRUEBA CP A, B y C con sus movimientos, las ventas `V-00000015` y `V-00000016`, dos turnos de prueba, un conteo y una programación semanal inactiva. También se cerró, cuadrado, el turno que estaba abierto desde las 10:48 a.m.

La última columna indica las pruebas automatizadas que comprueban lo mismo en la API; todas se aprobaron en Debug y Release, pero no sustituyen la ejecución manual.

Al ejecutar un CP, anota el resultado obtenido, cambia el estado y agrega fecha, responsable y captura.

| CP | Resultado esperado | Resultado obtenido en la aplicación | Estado | Respaldo automatizado |
| --- | --- | --- | --- | --- |
| CP-001 | Inicia sesión y ve las funciones de su rol. | Sin ejecutar: requiere que una persona escriba las credenciales | Pendiente | `Login_WithValidCredentials_ReturnsUserAndSecureCookie_AndStoresOnlyTheHash` |
| CP-002 | Rechazo sin indicar qué dato falló. | Sin ejecutar: requiere que una persona escriba las credenciales | Pendiente | `Login_Rejections_AreIndistinguishable` |
| CP-003 | Usuario desactivado: el mismo rechazo que CP-002. | Sin ejecutar: requiere que una persona escriba las credenciales | Pendiente | `Login_Rejections_AreIndistinguishable` |
| CP-004 | La entrada aumenta las existencias y registra el movimiento. | Entrada de 10: las existencias pasaron de 1 a 11. El movimiento muestra tipo, usuario y fecha ([captura](verification/screenshots/cp-004-movimientos.jpg)). | Aprobado | `Entry_OfOneProduct_AddsTheQuantity_AndRecordsTheMovement` |
| CP-005 | Entrada con cantidad inválida: no cambia nada. | `0` y `-5` se cambiaron por `1` sin aviso, y al enviar `-5` se registró una entrada de 1 ([captura](verification/screenshots/cp-005-cantidad.jpg)). INC-011. Corregido y aprobado en local ([0](verification/screenshots/local-cp-005-cero.jpg), [-5](verification/screenshots/local-cp-005-negativa.jpg)); falta desplegarlo. | **Fallido** | `Entry_WithInvalidData_Returns400` |
| CP-006 | Entrada de producto inexistente o desactivado: se impide. | El buscador responde «Sin productos activos» con el producto [desactivado](verification/screenshots/cp-006-desactivado.jpg) y con un código [inexistente](verification/screenshots/cp-006-inexistente.jpg). | Aprobado | `Entry_WithAMissingProduct_Returns404_AndSavesNoLine`, `Entry_WithAnInactiveProduct_Returns409_AndSavesNoLine` |
| CP-007 | El ajuste actualiza existencias y conserva el historial. | Ajuste a 10 con motivo: de 0 a 10. Los movimientos anteriores siguen en el historial ([captura](verification/screenshots/cp-004-movimientos.jpg)). | Aprobado | `Adjust_SetsTheActualStock_AndRecordsTheMovement`, `Adjust_KeepsThePreviousMovements` |
| CP-008 | Ajuste negativo: se rechaza. | `-5` se guardó como `0` y las existencias pasaron de 11 a 0 ([antes](verification/screenshots/cp-008-antes.jpg), [después](verification/screenshots/cp-008-despues.jpg)). INC-011. Corregido y aprobado en local ([captura](verification/screenshots/local-cp-008.jpg)); falta desplegarlo. | **Fallido** | `Adjust_WithInvalidData_Returns400` |
| CP-009 | Ajuste sin motivo: se solicita. | «Escribe el motivo del ajuste.» Las existencias no cambiaron ([captura](verification/screenshots/cp-009-sin-motivo.jpg)). | Aprobado | `Adjust_WithInvalidData_Returns400` |
| CP-010 | Registra la venta, el cambio y los movimientos. | Venta `V-00000015`: total $45.50, recibido $50.00 y cambio $4.50 ([captura](verification/screenshots/cp-010-venta.jpg)). Las existencias bajaron de 10 a 8 y de 10 a 9 ([movimientos](verification/screenshots/cp-010-movimientos.jpg)). | Aprobado | `Register_SeveralProducts_InAShiftOpenedByAnotherUser_ChainsTheMovements` |
| CP-011 | Existencias insuficientes: no hay cambios parciales. | 99 unidades: «No hay existencias suficientes de PRUEBA CP A: quedan 10 uds.» ([captura](verification/screenshots/cp-011-existencias.jpg)). La venta siguiente partió de 10, así que no hubo cambios. | Aprobado | `Register_Conflicts_Return409_AndSaveNothing` |
| CP-012 | Producto desactivado, cantidad o importe inválido: no se vende. | El producto [desactivado](verification/screenshots/cp-012-desactivado.jpg) no aparece y el [importe menor](verification/screenshots/cp-012-importe.jpg) se rechaza, pero la cantidad `0` se cambió por `1` sin aviso ([captura](verification/screenshots/cp-012-cantidad.jpg)). INC-011. Corregido y aprobado en local ([captura](verification/screenshots/local-cp-012.jpg)); falta desplegarlo. | **Fallido** | `Register_Conflicts_Return409_AndSaveNothing`, `Register_WithInvalidData_Returns400_AndSavesNothing` |
| CP-013 | La programación queda activa y llega el correo. | La programación mensual quedó activa, con próxima ejecución el 01/01/2027 ([captura](verification/screenshots/cp-013-creada.jpg)). Falta recibir el correo. | Pendiente | `Create_ThenList_ReturnsItActiveWithAFutureRun`, `Run_SendsTheReportToActiveAdministratorsOnly` (correo simulado) |
| CP-014 | Programación inválida o repetida: no se registra. | Frecuencia repetida: «Ya existe una programación con esa frecuencia.» ([captura](verification/screenshots/cp-014-repetida.jpg)). El formulario no permite enviar una frecuencia inválida o vacía. | Aprobado | `Create_WithInvalidData_Returns400`, `Save_WithAFrequencyInUse_Returns409` |
| CP-015 | Se guardan los cambios de la programación. | De mensual a semanal: la próxima ejecución cambió al 14/12/2026 ([captura](verification/screenshots/cp-015-editada.jpg)). | Aprobado | `Update_RecalculatesTheNextRun_AndClearsTheFailure` |
| CP-016 | La programación desactivada deja de generar reportes. | Quedó inactiva y sin próxima ejecución ([captura](verification/screenshots/cp-016-desactivada.jpg)). Falta confirmar el 14/12/2026 que no se genera. | Pendiente | `Run_SkipsInactiveSchedules` |
| CP-017 | Sin turno abierto no se vende. | Al confirmar una venta con el turno ya cerrado: «No hay un turno de caja abierto.» ([captura](verification/screenshots/cp-017-sin-turno.jpg)). | Aprobado | `Register_WithoutAnOpenShift_Returns409_AndSavesNothing`, `Register_AfterTheShiftIsClosed_Returns409` |
| CP-018 | El cierre muestra caja cuadrada, faltante o sobrante. | Tres cierres: [caja cuadrada](verification/screenshots/cp-018-cuadrada.jpg), [faltante de $2.00](verification/screenshots/cp-018-faltante.jpg) y [sobrante de $10.00](verification/screenshots/cp-018-sobrante.jpg). El [historial](verification/screenshots/cp-018-historial.jpg) guarda usuario, fecha y hora. | Aprobado | `Close_ByTheClerkWhoOpenedIt_SavesTheClosing_AndReportsTheResult` |
| CP-019 | Un turno cerrado no se cierra otra vez. | Segundo cierre desde otra pestaña: «El turno de caja ya está cerrado.» ([captura](verification/screenshots/cp-019-cerrado.jpg)). | Aprobado | `Close_Twice_Returns409` |
| CP-020 | El turno abre con un monto válido, incluido $0.00. | Abrió con $0.00, usuario, fecha y hora ([captura](verification/screenshots/cp-020-cero.jpg)). El turno de las 10:48 a.m. se había abierto con $1,000.00. | Aprobado | `Open_WithZeroBalance_AsClerk_IsTheOpenShift` |
| CP-021 | Monto vacío, no numérico o negativo: no abre. | El monto [vacío](verification/screenshots/cp-021-vacio.jpg) y el no numérico se rechazan, pero con `-50` el turno se abrió con $0.00 ([antes](verification/screenshots/cp-021-negativo.jpg), [después](verification/screenshots/cp-021-abierto.jpg)). INC-011. Corregido y aprobado en local ([captura](verification/screenshots/local-cp-021.jpg)); falta desplegarlo. | **Fallido** | `Open_WithAnInvalidBalance_Returns400_AndOpensNothing` |

## Integración

| Comprobación | Estado | Evidencia |
| --- | --- | --- |
| API con PostgreSQL: funciones SQL, transacciones y bloqueos | Aprobada | 322 casos en Debug y Release |
| Migraciones de la base | Aprobada | [Database CI](https://github.com/AngelAstorgaProjects/Inventory.System/actions/runs/48082055183) |
| Venta con caja, inventario y corte | Aprobada | `CutAndClosing_IncludeTheSalesRegisteredThroughTheApi`, `SalesAndClosing_AtTheSameTime_LeaveNoSaleOutsideTheExpectedCash` |
| Frontend y API desplegados bajo un origen | Aprobada | Las rutas `/api` del frontend llegan a la API ([punto 2](verification/manual-checks.txt)) |
| API con Brevo | Pendiente | Solo se probó con respuestas simuladas |
| GitHub Actions con el endpoint de reportes | Pendiente | El workflow nunca se ha ejecutado |
| Notificaciones push en un navegador real | Pendiente | Solo se probó con un servicio simulado |

## Seguridad y permisos

### Permisos por rol

Comprobados con las pruebas de integración en Debug y Release. "Sí" significa que el rol tiene acceso.

| Función | Administrador | Cajero | Sin sesión |
| --- | --- | --- | --- |
| Usuarios | Sí | `403` | `401` |
| Consultar productos | Sí | Sí | `401` |
| Crear, editar y cambiar estado de productos | Sí | `403` | `401` (1) |
| Entradas, ajustes, movimientos y exportación | Sí | `403` | `401` |
| Abrir turno y consultar el turno abierto | Sí | Sí | `401` |
| Cerrar turno | Cualquiera | Solo el suyo; otro, `403` | `401` (1) |
| Historial, detalle y corte de caja | Sí | `403` | `401` (1) |
| Registrar ventas y escanear | Sí | Sí | `401` |
| Enviar ventas sin conexión de otro usuario | Sí | `403` | `401` |
| Historial y detalle de ventas | Sí | `403` | `401` |
| Conteos y discrepancias | Sí | `403` | `401` (1) |
| Resumen de inicio | Sí | `403` | `401` |
| Programar reportes | Sí | `403` | `401` |
| Suscribirse a notificaciones | Sí | `403` | `401` (1) |

(1) Se revisó `[Authorize]` en el código. No hay una prueba específica sin sesión para esa función.

El endpoint que ejecuta los reportes no usa sesión: exige una clave y sin ella responde `401`, incluso a un administrador.

### Otras comprobaciones

| Comprobación | Estado | Evidencia |
| --- | --- | --- |
| Cookie con `HttpOnly`, `Secure` y `SameSite=Strict`; solo se guarda el hash del token | Aprobada | `LoginTests` |
| Rotación del *refresh token* y rechazo del anterior | Aprobada | `RefreshTests` |
| Protección CSRF al renovar | Aprobada | `Refresh_FailingTheCsrfCheck_IsForbidden_AndDoesNotRotate` |
| Límite de peticiones en la API | Aprobada | `RateLimitTests`, `Run_OverTheLimitPerIp_Returns429` |
| Límite de peticiones por usuario real detrás de un proxy | Pendiente | INC-010 |
| CORS limitado al origen del frontend | Aprobada | `Scans_FromAnotherOrigin_OnlyTheFrontendCanListen` |
| Comodines de SQL y fórmulas de Excel tratados como texto | Aprobada | `List_TreatsWildcardsLiterally`, `Text_IsNeverAFormulaOrANumber_AndAcceptsControlCharacters` |
| Dependencias sin vulnerabilidades conocidas | Aprobada | [Punto 4](verification/manual-checks.txt) |
| Sin secretos en el historial de git | Aprobada | Búsqueda por patrones, no exhaustiva ([punto 5](verification/manual-checks.txt)) |
| Pérdida inmediata del acceso al desactivar o cambiar el rol | **Fallida**, riesgo aceptado | INC-009 |

## Incidencias y seguimiento

Reconstruidas con los commits, los PR y las ejecuciones de GitHub Actions. **Cerrada** significa corregida y comprobada de nuevo. **Corregida** significa que falta repetir la comprobación.

| ID | Fecha | Incidencia | Corrección | Comprobación posterior | Estado |
| --- | --- | --- | --- | --- | --- |
| INC-001 | 2026-11-20 | Backend CI no compilaba: la solución usaba rutas absolutas y sobraba un `using` ([ejecución](https://github.com/AngelAstorgaProjects/Inventory.System/actions/runs/44682641246)). | `01bdf07`, `fffb3c9` | Backend CI aprobado | Cerrada |
| INC-002 | 2026-12-03 | El inicio de sesión con un usuario inexistente no respondía `401`, porque el hash de relleno estaba incompleto. | `3e8a594` | `Login_Rejections_AreIndistinguishable` | Cerrada |
| INC-003 | 2026-12-04 | El menú de navegación en celular perdió su estilo. | `59cb19d` | Falta revisarlo en un celular | Corregida |
| INC-004 | 2026-12-08 | Una prueba del calendario de reportes fallaba en CI por los cambios de horario del año elegido ([ejecución](https://github.com/AngelAstorgaProjects/Inventory.System/actions/runs/48055671360)). | `6539e02`, PR #44 | [Backend CI aprobado](https://github.com/AngelAstorgaProjects/Inventory.System/actions/runs/48057393971) | Cerrada |
| INC-005 | 2026-12-08 | La venta se podía modificar mientras el servidor no respondía. | `2213466` | Falta repetirlo en pantalla | Corregida |
| INC-006 | 2026-12-08 | El límite de 12 horas sin conexión no se revisaba al vender. | `58f3953` | Falta repetirlo en pantalla | Corregida |
| INC-007 | 2026-12-08 | Un código escaneado tarde podía llegar a otra venta. | `153efb8` | `ScansTests`, `ScanRelayTests`, `scans.test.mjs` | Cerrada |
| INC-008 | 2026-12-08 | En Render, los códigos del teléfono no llegaban a la venta porque el proxy retenía los eventos. | `30ebce5`, PR #51 | `Scans_FromAnotherOrigin_OnlyTheFrontendCanListen`; el dueño confirmó que funciona en Render | Cerrada |
| INC-009 | 2026-12-08 | Un usuario desactivado, o un administrador cambiado a cajero, conserva su acceso hasta que vence su token. | No se corrige: el dueño aceptó la espera de 15 minutos el 2026-12-08 | RF-006, RNF-002 y ADR-001 actualizados | Aceptada |
| INC-010 | 2026-12-04 | En Render, el límite por IP cuenta la IP del proxy, así que varios usuarios pueden compartir el mismo límite. | Aplazada hasta elegir el servidor definitivo | — | **Abierta** |
| INC-011 | 2026-12-08 | Los campos numéricos cambian un valor inválido por el mínimo sin avisar, y se guarda (CP-005, CP-008, CP-012 y CP-021). | `9d767e8`, sin desplegar | Aprobada en local; falta repetir los cuatro CP en Render | Corregida |
| INC-012 | 2026-12-08 | Al buscar un segundo producto y pulsar Enter se agregaba el anterior ([captura](verification/screenshots/inc-012-buscador.jpg)). | `b749e43`, sin desplegar | Aprobada en local en ventas y entradas ([captura](verification/screenshots/local-inc-012.jpg)); falta repetirla en Render. Un Enter antes de que termine la búsqueda ya no agrega nada | Corregida |

### INC-011: los campos numéricos cambian los valores inválidos

- **Impacto:** un dato mal escrito se guarda como otro válido. El caso más grave dejó en 0 las existencias de un producto al escribir `-5` en un ajuste.
- **Causa:** los campos tenían un mínimo, un máximo o cero decimales. El componente `InputNumber` ajusta el valor a esos límites al salir del campo, antes de que se revisen las reglas del formulario.
- **Por qué no se detectó:** la API rechaza esos valores, pero nunca los recibía, y las pruebas del frontend no abren las pantallas.
- **Corrección:** se quitaron esos límites en entradas, ajustes, ventas, caja, productos y discrepancias, de modo que las reglas muestran su mensaje. El conteo no tenía regla y ahora la tiene. Una regla de lint impide volver a usar esos límites.
- **Comprobado en local:** entrada, ajuste, venta, apertura de turno y [conteo](verification/screenshots/local-conteo.jpg). El cierre de turno, el precio del producto y la resolución de diferencias recibieron el mismo cambio, pero no se probaron en pantalla.

### INC-009: el acceso no se retira de inmediato

- **Impacto:** un administrador desactivado puede seguir consultando y modificando datos durante un máximo de 15 minutos, la vigencia predeterminada del token.
- **Causa:** la API toma el rol del token y no consulta el estado del usuario en cada petición.
- **Contradicción:** el [ADR-001](adr/ADR-001-autenticacion-jwt-y-refresh-token.md) acepta esa espera al **cerrar sesión**, pero RF-006 exigía que un usuario desactivado no realizara nuevas operaciones.
- **Decisión del dueño (2026-12-08):** aceptar la espera. La alternativa era consultar el estado y el rol del usuario en cada petición.
- **Condición:** `Jwt:AccessTokenMinutes` no debe superar 15. La API admite hasta 60, así que hay que revisarlo en la configuración del servidor.

## Pendientes para cerrar la verificación

1. Agregar las salidas de las pruebas ejecutadas en el servidor definitivo: HTTPS, restauración y rendimiento.
2. Desplegar las correcciones de INC-011 e INC-012 y repetir en Render CP-005, CP-008, CP-012, CP-021, el buscador y un conteo con cantidad negativa.
3. Ejecutar CP-001, CP-002 y CP-003, y confirmar CP-016 el 14/12/2026.
4. Configurar Brevo y los secretos, ejecutar el workflow de reportes y recibir un correo real (CP-013).
5. Probar en Android y iPhone la venta sin conexión y el lector, con los pasos de [CURRENT_TASK.md](CURRENT_TASK.md).
6. Repetir INC-003, INC-005 e INC-006 en pantalla.
7. Completar las comprobaciones que faltan en RF-008 y RF-011.
8. Adjuntar la evidencia de la primera copia diaria: nombre, fecha y tamaño del archivo (RNF-006).
9. Resolver INC-010 en el servidor definitivo.

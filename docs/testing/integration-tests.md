# Pruebas de integración

Comprueban la API junto con una base PostgreSQL real: permisos, validación, funciones SQL, transacciones y bloqueos. Son 192 pruebas que generan 322 casos. En la ejecución del 2026-12-08 se aprobaron todos.

Las pruebas de piezas aisladas están en [Pruebas unitarias](unit-tests.md).

## Cómo funcionan

- `ApiFactory` inicia la API en memoria con `WebApplicationFactory` y las pruebas le envían peticiones HTTP.
- La base se crea con las migraciones de Flyway. Fuera de CI su nombre debe terminar en `_test`; si no, las pruebas se niegan a correr.
- Cada prueba crea los datos que necesita y los borra al terminar.
- Las pruebas de caja y ventas no corren al mismo tiempo, porque solo puede haber un turno abierto.
- Las de inicio corren solas, porque el resumen cuenta todas las ventas y productos de la base. Desactivan los productos que hayan dejado otras ejecuciones.
- No se envían notificaciones, correos ni datos de monitoreo. Los correos de los reportes los recibe un envío simulado.

## Cómo ejecutarlas

Primero prepara la base de pruebas como indica el [README del backend](../../Inventory.System.Backend/README.md#pruebas). Después, desde `Inventory.System.Backend`:

```powershell
dotnet test .\Inventory.System.Tests --filter "FullyQualifiedName~Tests.Integration"
```

También se ejecutan en GitHub Actions con el workflow [Backend CI](../../.github/workflows/backend-build.yml).

## Resumen

**Pruebas** son los métodos escritos y **casos** son sus ejecuciones. Una prueba con `[Theory]` se repite con varios datos y cada repetición cuenta como un caso.

| Módulo | Pruebas | Casos |
| --- | ---: | ---: |
| Autenticación | 11 | 14 |
| Usuarios | 20 | 33 |
| Productos | 20 | 30 |
| Inventario | 27 | 56 |
| Caja | 23 | 38 |
| Ventas | 46 | 77 |
| Discrepancias | 14 | 30 |
| Notificaciones | 6 | 8 |
| Inicio | 5 | 9 |
| Reportes programados | 20 | 27 |
| **Total** | **192** | **322** |

## Autenticación

Inicio de sesión, renovación con el *refresh token*, cierre de sesión y límite de intentos.

**Archivo:** [LoginTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Integration/Auth/LoginTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Login_WithValidCredentials_ReturnsUserAndSecureCookie_AndStoresOnlyTheHash` | Con credenciales correctas devuelve el token y los datos del usuario, envía la cookie con `HttpOnly`, `Secure` y `SameSite=Strict`, y no guarda el *refresh token* original. | 1 |
| `Login_Rejections_AreIndistinguishable` | Contraseña incorrecta, usuario inexistente y usuario desactivado reciben la misma respuesta `401`, para no revelar qué dato falló. | 1 |

**Archivo:** [LogoutTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Integration/Auth/LogoutTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Logout_RevokesOnlyTheCurrentSession` | Cerrar sesión revoca solo la sesión actual y borra la cookie; otra sesión del mismo usuario sigue funcionando. | 1 |

**Archivo:** [RateLimitTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Integration/Auth/RateLimitTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Login_OverTheLimitPerIp_Returns429` | El sexto inicio de sesión desde la misma IP se rechaza con `429` y `Retry-After`. | 1 |
| `Refresh_OverTheLimitPerIp_Returns429` | La undécima renovación desde la misma IP, con tokens distintos, se rechaza con `429`. | 1 |
| `Refresh_OverTheLimitPerToken_Returns429` | La sexta renovación con el mismo token se rechaza con `429`. | 1 |

**Archivo:** [RefreshTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Integration/Auth/RefreshTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Refresh_RotatesTheToken_AndReturnsTheUser` | Renovar devuelve al usuario y un *refresh token* nuevo que funciona. | 1 |
| `Refresh_WithARotatedToken_IsRejected_WithoutDeletingTheCookie` | Un token ya usado se rechaza con `401` sin borrar la cookie, para no cerrar la sesión de la pestaña que sí renovó. | 1 |
| `Refresh_Simultaneously_OnlyOneSucceeds` | De dos renovaciones simultáneas con el mismo token, solo una tiene éxito. | 1 |
| `Refresh_WhenTheSessionStopsBeingValidAfterLogin_IsRejected` | No se puede renovar si después de entrar se desactiva el usuario o vence la sesión. | 2 |
| `Refresh_FailingTheCsrfCheck_IsForbidden_AndDoesNotRotate` | Sin el encabezado CSRF, con un origen no permitido o sin origen, se responde `403` y el token no cambia. | 3 |

## Usuarios

Alta, edición, consulta y cambio de estado. Solo el administrador tiene acceso.

**Archivo:** [UsersTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Integration/Users/UsersTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Create_AsAdmin_Returns201_AndTheNewUserCanLogIn` | El administrador crea un usuario y ese usuario puede iniciar sesión. | 1 |
| `Create_WithUsernameInUse_Returns409WithUsernameCode` | Un nombre de usuario repetido se rechaza con `409` y el código de ese campo. | 1 |
| `Create_WithEmailInUse_Returns409WithEmailCode` | Un correo repetido se rechaza con `409` y el código de ese campo. | 1 |
| `Create_WithInvalidData_Returns400` | Se rechazan con `400` el nombre de usuario vacío o largo, el nombre vacío, el apellido largo, el correo sin formato válido, el rol inexistente, numérico o faltante, y la contraseña faltante, corta o larga. | 11 |
| `Update_WithoutPassword_ChangesDataAndKeepsThePassword` | Editar sin contraseña cambia los datos y conserva la contraseña actual. | 1 |
| `Update_WithPassword_ReplacesIt` | Editar con contraseña nueva reemplaza la anterior. | 1 |
| `Update_WithShortPassword_Returns400` | Una contraseña nueva demasiado corta se rechaza con `400`. | 1 |
| `Update_KeepingItsOwnUsernameAndEmail_IsNotAConflict` | Guardar con el mismo nombre de usuario y correo propios no se toma como repetido. | 1 |
| `Update_WithUsernameOrEmailOfAnotherUser_Returns409WithMatchingCode` | Usar el nombre de usuario o el correo de otra persona responde `409` con el código correspondiente. | 1 |
| `Update_RemovingOwnAdminRole_Returns409` | Un administrador no puede quitarse su propio rol. | 1 |
| `Update_WhenMissing_Returns404` | Editar un usuario inexistente responde `404`. | 1 |
| `Deactivate_BlocksLoginAndRefresh_AndReactivateAllowsLoginAgain` | Un usuario desactivado no puede entrar ni renovar su sesión; al reactivarlo puede volver a entrar. | 1 |
| `Deactivate_Self_Returns409` | Un administrador no puede desactivarse a sí mismo. | 1 |
| `SetStatus_WhenMissing_Returns404` | Cambiar el estado de un usuario inexistente responde `404`. | 1 |
| `SetStatus_WithoutIsActive_Returns400` | Cambiar el estado sin indicar el valor responde `400`. | 1 |
| `GetById_WhenMissing_Returns404` | Consultar un usuario inexistente responde `404`. | 1 |
| `List_FiltersBySearchRoleAndStatus_AndOrdersByUsername` | La lista filtra por texto, rol y estado, y ordena por nombre de usuario. | 1 |
| `List_WithInvalidQuery_Returns400` | Se rechazan un orden o rol inexistente, la página 0 y más de 100 elementos por página. | 4 |
| `EveryEndpoint_AsClerk_Returns403` | El cajero recibe `403` en todos los endpoints de usuarios. | 1 |
| `Users_WithoutSession_Return401` | Sin sesión se responde `401`. | 1 |

## Productos

Catálogo de productos. El administrador lo modifica y el cajero solo lo consulta.

**Archivo:** [ProductsTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Integration/Products/ProductsTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Create_AsAdmin_Returns201_WithZeroStock` | El administrador crea un producto, que empieza con cero existencias. | 1 |
| `Create_AsClerk_Returns403` | El cajero no puede crear productos. | 1 |
| `Create_WithBarcodeInUse_Returns409` | Un código de barras repetido se rechaza con `409`. | 1 |
| `Create_WithInvalidData_Returns400` | Se rechazan el nombre vacío, en blanco, largo o faltante, el código demasiado largo y el precio negativo, con tres decimales, mayor al límite o faltante. | 9 |
| `Update_AsAdmin_ChangesData_AndKeepsStock` | Editar cambia los datos sin modificar las existencias. | 1 |
| `Update_AsClerk_Returns403` | El cajero no puede editar productos. | 1 |
| `Update_WhenMissing_Returns404` | Editar un producto inexistente responde `404`. | 1 |
| `Update_WithBarcodeOfAnotherProduct_Returns409` | No se puede usar el código de barras de otro producto. | 1 |
| `SetStatus_AsAdmin_DeactivatesAndReactivates` | El administrador desactiva y reactiva un producto. | 1 |
| `SetStatus_AsClerk_Returns403` | El cajero no puede cambiar el estado. | 1 |
| `SetStatus_Twice_KeepsTheRequestedValue` | Repetir la misma solicitud conserva el estado pedido, sin alternarlo. | 1 |
| `SetStatus_WhenMissing_Returns404` | Cambiar el estado de un producto inexistente responde `404`. | 1 |
| `SetStatus_WithoutIsActive_Returns400` | Cambiar el estado sin indicar el valor responde `400`. | 1 |
| `GetById_AsClerk_ReturnsDetail` | El cajero puede consultar el detalle. | 1 |
| `GetById_WhenMissing_Returns404` | Consultar un producto inexistente responde `404`. | 1 |
| `List_FiltersBySearchAndStatus_AndOrdersByPrice` | La lista filtra por texto y estado, y ordena por precio. | 1 |
| `List_SearchesByBarcode_AndPaginates` | La lista busca por código de barras y divide los resultados en páginas. | 1 |
| `List_TreatsWildcardsLiterally` | Los comodines de SQL se buscan como texto normal. | 1 |
| `List_WithInvalidQuery_Returns400` | Se rechazan un orden inexistente, la página 0 y más de 100 elementos por página. | 3 |
| `Products_WithoutSession_Return401` | Sin sesión se responde `401`. | 1 |

## Inventario

Entradas, ajustes e historial de movimientos. Solo el administrador tiene acceso.

**Archivo:** [InventoryTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Integration/Inventory/InventoryTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Entry_OfOneProduct_AddsTheQuantity_AndRecordsTheMovement` | Una entrada suma la cantidad a las existencias y registra el movimiento. | 1 |
| `Entry_OfSeveralProducts_AddsEachQuantity` | Una entrada con varios productos suma la cantidad de cada uno. | 1 |
| `Entry_WithInvalidData_Returns400` | Se rechazan la entrada sin productos, la cantidad cero, negativa o faltante, el producto faltante o repetido, una línea nula, el motivo demasiado largo y el exceso de productos. | 10 |
| `Entry_WithALineOutOfRange_Returns400_AndSavesNoLine` | Si una cantidad supera el límite, no se guarda ningún producto de la entrada. | 1 |
| `Entry_WithAMissingProduct_Returns404_AndSavesNoLine` | Si un producto no existe, no se guarda nada. | 1 |
| `Entry_WithAnInactiveProduct_Returns409_AndSavesNoLine` | Si un producto está desactivado, no se guarda nada. | 1 |
| `Entry_WhenAMovementFailsAfterTheStockUpdate_RollsBackEveryLine` | Si falla el registro del movimiento después de cambiar las existencias, se revierte toda la entrada. | 1 |
| `Adjust_SetsTheActualStock_AndRecordsTheMovement` | Un ajuste deja las existencias en la cantidad real y registra el movimiento. | 1 |
| `Adjust_SeveralProducts_SetsEachActualStock` | Un ajuste con varios productos deja cada uno en su cantidad real. | 1 |
| `Adjust_WithOneLineWithoutChange_Returns409_AndSavesNoLine` | Si un producto del ajuste no cambia, no se guarda ninguno. | 1 |
| `Adjust_KeepsThePreviousMovements` | Un ajuste conserva los movimientos anteriores. | 1 |
| `Adjust_ToTheRecordedStock_Returns409` | Un ajuste que no cambia las existencias se rechaza con `409`. | 1 |
| `Adjust_WithInvalidData_Returns400` | Se rechazan el ajuste sin productos, las existencias negativas o faltantes, el producto faltante o repetido, una línea nula, el motivo vacío, en blanco, faltante o demasiado largo, y el exceso de productos. | 12 |
| `Adjust_AMissingProduct_Returns404` | Ajustar un producto inexistente responde `404`. | 1 |
| `Adjust_AnInactiveProduct_Returns409` | Ajustar un producto desactivado responde `409`. | 1 |
| `Entries_AtTheSameTime_OnTheSameProduct_ChainTheirMovements` | Ocho entradas simultáneas del mismo producto suman bien, y sus movimientos quedan encadenados. | 1 |
| `EntryAndAdjustment_AtTheSameTime_ChainTheirMovements` | Una entrada y un ajuste simultáneos dejan movimientos encadenados. | 1 |
| `UpdateProductStock_WithAStalePreviousStock_ChangesNothing` | La función SQL no actualiza si las existencias anteriores ya no coinciden. | 1 |
| `List_FiltersBySearchTypeAndDates_NewestFirst` | El historial filtra por texto, tipo y fechas, con lo más reciente primero. | 1 |
| `List_FiltersByProductId_WhenAnotherNameContainsTheSameText` | El historial de un producto no incluye otros con nombre parecido. | 1 |
| `List_ShowsMovementsOfInactiveProducts` | El historial incluye movimientos de productos desactivados. | 1 |
| `List_WithInvalidQuery_Returns400` | Se rechazan un tipo u orden inexistente, la página 0, más de 100 elementos por página y un rango de fechas invertido. | 5 |
| `Export_WithInvalidQuery_Returns400` | Se rechaza la exportación sin periodo completo, sin zona horaria o con una inexistente, con un periodo vacío y con un tipo inexistente. | 6 |
| `GetById_WhenMissing_Returns404` | Consultar un movimiento inexistente responde `404`. | 1 |
| `EveryEndpoint_AsClerk_Returns403_AndChangesNothing` | El cajero recibe `403` y no cambia ningún dato. | 1 |
| `Movements_WithoutSession_Return401` | Sin sesión se responde `401`. | 1 |
| `EntryAndAdjustment_FixNegativeStock` | Una entrada y un ajuste corrigen existencias negativas. | 1 |

## Caja

Apertura y cierre de turnos, arqueo, historial y corte de caja.

**Archivo:** [CashTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Integration/Cash/CashTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Open_WithZeroBalance_AsClerk_IsTheOpenShift` | El cajero puede abrir un turno con $0.00. | 1 |
| `Open_WithAnInvalidBalance_Returns400_AndOpensNothing` | Se rechaza el monto faltante, nulo, negativo, no numérico, con tres decimales o mayor al límite, y no se abre el turno. | 6 |
| `Open_WhileAnotherIsOpen_Returns409` | No se puede abrir un turno si ya hay otro abierto. | 1 |
| `Openings_AtTheSameTime_OpenOnlyOneShift` | De seis aperturas simultáneas, solo una abre el turno. | 1 |
| `GetOpen_WithoutAnOpenShift_Returns404` | Sin turno abierto, la consulta responde `404`. | 1 |
| `GetOpen_WithSales_ShowsTheirCountTotalAndTheExpectedCash` | El turno abierto muestra el número de ventas, su total y el efectivo esperado. | 1 |
| `Close_ByTheClerkWhoOpenedIt_SavesTheClosing_AndReportsTheResult` | El cajero que abrió el turno lo cierra, y el resultado es caja cuadrada, faltante o sobrante según lo contado. | 3 |
| `Close_WithoutSales_ExpectsTheOpeningBalance_AndLeavesNoOpenShift` | Sin ventas se espera el monto inicial, y al cerrar no queda turno abierto. | 1 |
| `Close_ByAnAdministrator_ClosesAShiftOpenedByAClerk` | El administrador puede cerrar el turno de un cajero. | 1 |
| `Close_ByAClerkWhoDidNotOpenIt_Returns403_AndSavesNothing` | Un cajero no puede cerrar el turno de otra persona. | 1 |
| `Close_WithAnInvalidAmount_Returns400_AndSavesNothing` | Se rechaza el efectivo contado faltante, negativo o con tres decimales. | 3 |
| `Close_AMissingShift_Returns404` | Cerrar un turno inexistente responde `404`. | 1 |
| `Close_Twice_Returns409` | Un turno cerrado no se puede cerrar otra vez. | 1 |
| `Closings_AtTheSameTime_SaveOnlyOne` | De cinco cierres simultáneos, solo se guarda uno. | 1 |
| `Cut_OfAShift_SumsByProduct_WithThePricesOfEachSale` | El corte de un turno suma por producto con el precio aplicado en cada venta. | 1 |
| `Cut_OfAPeriod_UsesTheSaleDates` | El corte por periodo usa la fecha de la venta y excluye el instante final del rango. | 1 |
| `Cut_OfAMissingShift_Returns404` | El corte de un turno inexistente responde `404`. | 1 |
| `Cut_WithoutExactlyAShiftOrAPeriod_Returns400` | Se rechaza el corte sin parámetros, con el periodo incompleto o con turno y periodo a la vez. | 3 |
| `List_FiltersByStatusAndOpeningDates_NewestFirst` | El historial filtra por estado y fecha de apertura, con lo más reciente primero. | 1 |
| `List_WithInvalidQuery_Returns400` | Se rechazan un estado u orden inexistente, la página 0, más de 100 elementos por página y un rango de fechas invertido. | 5 |
| `GetById_WhenMissing_Returns404` | Consultar un turno inexistente responde `404`. | 1 |
| `HistoryDetailAndCut_AsClerk_Return403` | El cajero no puede ver el historial, el detalle ni el corte. | 1 |
| `Cash_WithoutSession_Returns401` | Sin sesión se responde `401`. | 1 |

## Ventas

Registro de ventas, historial y detalle. Es el flujo que une caja, productos e inventario.

**Archivo:** [SalesTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Integration/Sales/SalesTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Register_OneProduct_AsClerk_SavesTheSaleItemStockAndMovement` | El cajero vende un producto: se guardan la venta, su partida y el movimiento, y bajan las existencias. | 1 |
| `Register_SeveralProducts_InAShiftOpenedByAnotherUser_ChainsTheMovements` | Se venden varios productos en el turno que abrió otra persona, con movimientos encadenados, cambio correcto y folios distintos. | 1 |
| `Register_KeepsThePriceOfTheSale_WhenTheProductPriceChangesLater` | Cambiar el precio de un producto no altera las ventas anteriores. | 1 |
| `Register_WhenThePriceChangedSinceTheScreenShowedIt_Returns409_AndSavesNothing` | Si el precio cambió mientras se armaba la venta, se responde `409` y no se guarda nada. | 1 |
| `Register_WithoutAnOpenShift_Returns409_AndSavesNothing` | Sin turno abierto no se puede vender. | 1 |
| `Register_AfterTheShiftIsClosed_Returns409` | Después de cerrar el turno no se puede vender. | 1 |
| `Register_WithInvalidData_Returns400_AndSavesNothing` | Se rechaza la venta con la lista de productos vacía o faltante, con cantidad cero, excesiva o faltante, con un producto repetido o con el importe recibido faltante, nulo, negativo o con tres decimales. | 10 |
| `Register_WithMoreThan100Products_Returns400` | Una venta admite 100 productos distintos como máximo. | 1 |
| `Register_WithoutAnId_Returns400_AndSavesNothing` | La venta necesita su identificador. | 2 |
| `Register_TheSameIdTwice_ReturnsTheFirstSale_AndChargesOnce` | Repetir una venta devuelve la original y no cobra dos veces. | 1 |
| `Register_TheSameIdAtTheSameTime_ChargesOnce` | Enviar la misma venta a la vez la registra una sola vez. | 1 |
| `Register_TheSameIdAfterTheShiftClosed_ReturnsTheFirstSale` | Repetir una venta después de cerrar el turno devuelve la original. | 1 |
| `Register_TheSameIdWithOtherData_Returns409_AndSavesNothingElse` | El mismo identificador con otros datos responde `409`. | 1 |
| `Register_Online_WithoutStock_Returns409_AndSavesNothing` | Con conexión, la venta sin existencias se sigue rechazando. | 2 |
| `Register_AMissingProduct_Returns404_AndSavesNothing` | Vender un producto inexistente responde `404` y no guarda nada. | 1 |
| `Register_Conflicts_Return409_AndSaveNothing` | Un producto desactivado, existencias insuficientes o un importe menor al total responden `409`, cada uno con su código, y no guardan nada. | 1 |
| `Register_WhenAStepFailsAfterTheFirstWrites_RollsBackEverything` | Si falla un paso después de empezar a guardar, se revierten la venta, las partidas, las existencias y los movimientos. | 1 |
| `Sales_AtTheSameTime_OfTheSameProduct_NeverSellMoreThanTheStock` | Ante ocho ventas simultáneas de un producto con cinco unidades, se registran cinco y se rechazan tres. | 1 |
| `SalesAndClosing_AtTheSameTime_LeaveNoSaleOutsideTheExpectedCash` | Si se vende mientras se cierra la caja, toda venta guardada se incluye en el efectivo esperado. | 1 |
| `CutAndClosing_IncludeTheSalesRegisteredThroughTheApi` | El corte y el cierre incluyen las ventas con sus precios aplicados. | 1 |
| `Export_HasEveryMovementOfThePeriod_WithTheSaleDataAndLocalDates` | El Excel de movimientos incluye todo el periodo y nada de fuera, con fechas locales, filtros usados y folio, precio aplicado e importe de las ventas. | 1 |
| `List_SearchesFiltersAndOrders` | El historial busca por folio, filtra por usuario y fechas, y ordena por total. | 1 |
| `List_WithInvalidQuery_Returns400` | Se rechazan un orden inexistente, la página 0, más de 100 elementos por página y un rango de fechas invertido. | 4 |
| `Detail_ShowsItemsAndTheMovementsTheyGenerated_AndTheMovementLinksBack` | El detalle muestra las partidas y sus movimientos, y el movimiento enlaza a su venta. | 1 |
| `Detail_WhenMissing_Returns404` | Consultar una venta inexistente responde `404`. | 1 |
| `HistoryAndDetail_AsClerk_Return403` | El cajero no puede ver el historial ni el detalle. | 1 |
| `Sales_WithoutSession_Return401` | Sin sesión se responde `401`. | 1 |

**Archivo:** [OfflineSalesTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Integration/Sales/OfflineSalesTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Offline_SavesTheSaleAtItsTime_AndTheMovementAtTheSyncTime` | La venta se guarda con la hora en que se cobró y el movimiento con la hora en que llegó. | 1 |
| `Offline_MoreThanTheStock_LeavesItNegative` | Una venta mayor que las existencias se registra y las deja negativas. | 1 |
| `Offline_KeepsTheChargedPrice_AndMarksTheChange` | Se conserva el precio cobrado y se marca si el del catálogo cambió. | 1 |
| `Offline_AnInactiveProduct_IsSavedAndMarked` | La venta de un producto desactivado se registra y se marca. | 1 |
| `Offline_InAClosedShift_IsLate_AndCountsInItsExpectedCash` | En un turno cerrado la venta queda como tardía y cuenta en su efectivo esperado. | 1 |
| `Offline_WithAWrongClock_IsSavedAtTheLimitOfTheShift_AndMarked` | Una hora imposible se ajusta al límite del turno y se marca. | 1 |
| `Offline_TheSameIdAtTheSameTimeAndLater_ChargesOnce` | Enviar la misma venta a la vez y después la registra una sola vez. | 1 |
| `Offline_AfterTheOnlineSaleWithTheSameId_ReturnsIt` | Si la venta ya se había registrado con conexión, se devuelve la original. | 1 |
| `Offline_OfAnotherSeller_OnlyAnAdministratorCanSendIt` | Solo un administrador puede enviar la venta de otro usuario. | 1 |
| `Offline_WithAMissingShiftOrProduct_Returns404_AndSavesNothing` | Un turno o un producto inexistente responde `404` y no guarda nada. | 1 |
| `Offline_WithAnAmountBelowTheTotal_Returns409_AndSavesNothing` | Un importe menor al total responde `409` y no guarda nada. | 1 |
| `Offline_WithInvalidData_Returns400_AndSavesNothing` | Los datos faltantes o inválidos responden `400` y no guardan nada. | 15 |
| `Offline_WithoutSession_Returns401` | Sin sesión se responde `401`. | 1 |

**Archivo:** [ScansTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Integration/Sales/ScansTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Scans_ReachTheListenerOfTheSameUser` | Un código enviado desde otra sesión del mismo usuario llega a la conexión abierta. | 1 |
| `Scans_AfterAnOlderScreenReconnects_StillReachTheNewestScreen` | Una pantalla anterior que se reconecta no quita los códigos a la más reciente. | 1 |
| `Scans_OfAnotherUser_Return409` | El código de otro usuario no se entrega y responde `409`. | 1 |
| `Scans_WithoutSession_Return401` | Sin sesión no se puede escuchar ni enviar. | 1 |
| `Scans_WithAnInvalidBarcode_Return400` | Un código vacío o de más de 50 caracteres responde `400`. | 2 |
| `Scans_FromAnotherOrigin_OnlyTheFrontendCanListen` | En producción, CORS solo permite escuchar, desde el origen del frontend y sin cookies. | 3 |

## Discrepancias

Conteos físicos, sus diferencias y su resolución. Comparten colección con Caja y Ventas porque necesitan la caja cerrada.

**Archivo:** [StockCountsTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Integration/StockCounts/StockCountsTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Register_SavesEachDifference_AndChangesNoStock` | El conteo guarda cada diferencia y no cambia existencias. | 1 |
| `Register_WithAnOpenShift_Returns409_AndSavesNothing` | Con un turno abierto no se guarda el conteo. | 1 |
| `Register_WithAnInactiveOrMissingProduct_SavesNothing` | Un producto inactivo o inexistente rechaza todo el conteo. | 1 |
| `Register_WithInvalidData_Returns400` | Se rechazan conteos vacíos, incompletos, negativos, con decimales o con productos repetidos. | 8 |
| `Resolve_WithAndWithoutAdjustment_ChangesOnlyTheAdjustedStock_AndKeepsTheDifference` | Solo cambia las existencias ajustadas, registra el movimiento de tipo resolución, lo enlaza con su conteo en ambos sentidos y conserva la diferencia original. | 1 |
| `Resolve_WithOneInvalidLine_Returns409_AndResolvesNoLine` | Si una línea no tiene diferencia pendiente, no se resuelve ninguna. | 1 |
| `Resolve_TheSameDifferenceAtTheSameTime_AdjustsOnce` | Tres resoluciones simultáneas de la misma diferencia registran un solo ajuste. | 1 |
| `Resolve_AMissingCountOrAProductOutsideIt_Returns404` | Un conteo inexistente o un producto que no se contó responde `404`. | 1 |
| `Resolve_WithInvalidData_Returns400` | Se rechazan resoluciones vacías, incompletas, repetidas o sin motivo válido. | 7 |
| `List_FiltersByProductPendingAndDates_NewestFirst_WithItsTotals` | La lista filtra por producto, pendientes y fechas, del más reciente al más antiguo, con sus totales. | 1 |
| `List_WithInvalidQuery_Returns400` | Se rechazan filtros no válidos. | 4 |
| `GetById_WhenMissing_Returns404` | Un conteo inexistente responde `404`. | 1 |
| `EveryEndpoint_AsClerk_Returns403_AndSavesNothing` | El cajero no puede usar ningún endpoint. | 1 |
| `Register_AndResolve_AProductWithNegativeStock` | Se puede contar y resolver un producto con existencias negativas. | 1 |

## Notificaciones

Suscripciones a los avisos de productos agotados.

**Archivo:** [NotificationsTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Integration/Notifications/NotificationsTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Subscribe_Twice_KeepsOneRow_OwnedByTheLastAdministrator` | Si dos administradores suscriben el mismo navegador, queda una sola suscripción, a nombre del último. | 1 |
| `Subscribe_WithAnInvalidEndpoint_Returns400` | Se rechaza una dirección sin HTTPS, no válida o vacía. | 3 |
| `Subscribe_WithoutKeys_Returns400` | Una suscripción sin claves responde `400`. | 1 |
| `Unsubscribe_RemovesOnlyTheCallersOwnSubscription` | Cada usuario solo puede borrar su propia suscripción. | 1 |
| `SubscribeAndPublicKey_AsClerk_Return403` | El cajero no puede suscribirse ni obtener la clave pública. | 1 |
| `PublicKey_WithoutPushKeys_IsNull` | Sin claves configuradas, la clave pública es nula. | 1 |

## Inicio

Resumen de ventas y existencias de la pantalla de inicio.

**Archivo:** [DashboardTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Integration/Dashboard/DashboardTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Summary_GroupsTheSalesByLocalDay` | Las ventas se suman por día local en tres zonas horarias, también junto a la medianoche, y los días sin ventas aparecen en cero. | 3 |
| `Summary_CountsProducts_AndListsTheLowestStockFirst` | Cuenta los productos, ignora los desactivados en las existencias bajas y lista primero los que tienen menos. | 1 |
| `Summary_ListsOnly8LowStockProducts_ButCountsThemAll` | La lista muestra 8 productos como máximo, pero el conteo los incluye a todos. | 1 |
| `Summary_WithoutAValidTimeZone_Returns400` | Se rechaza una zona horaria vacía, inexistente o con nombre de Windows. | 3 |
| `Summary_WithoutSession_Returns401_AndAsClerk_Returns403` | Sin sesión responde `401` y a un cajero, `403`. | 1 |

## Reportes programados

Administración de las programaciones y ejecución de los reportes vencidos.

**Archivo:** [ReportSchedulesTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Integration/Reports/ReportSchedulesTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Create_ThenList_ReturnsItActiveWithAFutureRun` | Una programación nueva aparece activa y con una próxima ejecución futura. | 1 |
| `Save_WithAFrequencyInUse_Returns409` | Crear o editar con una frecuencia ya usada responde `409`. | 1 |
| `Create_WithInvalidData_Returns400` | Se rechazan frecuencias y zonas horarias faltantes o no válidas. | 6 |
| `Update_RecalculatesTheNextRun_AndClearsTheFailure` | Editar recalcula la próxima ejecución y borra el fallo. | 1 |
| `Update_AnInactiveSchedule_KeepsItInactive` | Editar una programación inactiva no la activa. | 1 |
| `Reactivate_StartsFromNow_AndClearsTheFailure` | Reactivar empieza desde ese momento y borra el fallo. | 1 |
| `Activate_WhenAlreadyActive_KeepsThePendingRun` | Activar una programación ya activa conserva el reporte pendiente y el fallo. | 1 |
| `UpdateAndStatus_OfAMissingSchedule_Return404` | Una programación inexistente responde `404`. | 1 |
| `Run_SendsTheReportToActiveAdministratorsOnly` | Solo los administradores activos reciben el reporte. | 1 |
| `Run_IncludesOnlyTheMovementsOfTheLocalPeriod` | El Excel solo incluye los movimientos del periodo local, también junto a la medianoche. | 1 |
| `Run_Twice_SendsOnce` | Dos ejecuciones seguidas envían un solo correo. | 1 |
| `Run_WhileAnotherIsSending_SkipsTheSchedule` | Una ejecución simultánea salta la programación en proceso. | 1 |
| `Run_SkipsInactiveSchedules` | Las programaciones inactivas no se envían. | 1 |
| `Run_WhenTheEmailFails_Returns500_SavesTheFailure_AndSendsItNextTime` | Si falla el correo, responde `500`, guarda el fallo y lo envía en la siguiente ejecución. | 1 |
| `Fail_AfterTheScheduleWasEdited_ChangesNothing` | Un fallo de una ejecución anterior no modifica una programación que ya no está vencida. | 1 |
| `Run_WhenTheCallerDisconnects_StillFinishes` | Si quien llama se desconecta, la ejecución termina y envía un solo correo. | 1 |
| `Run_WithAMissingOrWrongKey_Returns401_AndSendsNothing` | Sin la clave correcta responde `401`, incluso con sesión de administrador, y no envía nada. | 3 |
| `Run_OverTheLimitPerIp_Returns429` | Al superar 10 peticiones por minuto responde `429`. | 1 |
| `Endpoints_AsClerk_Return403` | El cajero no puede administrar programaciones. | 1 |
| `Endpoints_WithoutSession_Return401` | Sin sesión responde `401`. | 1 |

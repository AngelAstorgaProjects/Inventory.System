# Pruebas unitarias

Comprueban piezas aisladas, sin base de datos ni red. El backend tiene 214 pruebas que generan 284 casos, y el frontend tiene 147 pruebas. En la ejecución del 2026-12-08 se aprobaron todas.

Las pruebas de la API con PostgreSQL están en [Pruebas de integración](integration-tests.md).

## Cómo ejecutarlas

Backend, desde `Inventory.System.Backend`:

```powershell
dotnet test .\Inventory.System.Tests --filter "FullyQualifiedName~Tests.Unit"
```

Frontend, desde `Inventory.System.Frontend`:

```powershell
pnpm test
```

También se ejecutan en GitHub Actions con los workflows [Backend CI](../../.github/workflows/backend-build.yml) y [Frontend build](../../.github/workflows/frontend-build.yml).

## Backend

Usan xUnit. Los repositorios y servicios externos se sustituyen por versiones simuladas. Los archivos se dividen según lo que revisan:

- **Entidades** (por ejemplo, `ProductTests` y `SaleEntitiesTests`): las reglas que protege cada entidad.
- **Servicios** (`*ServiceTests`): las decisiones de cada caso de uso y el orden de sus pasos.
- **Contratos** (`*ContractsTests`): la validación y conversión de los datos que recibe la API.

**Pruebas** son los métodos escritos y **casos** son sus ejecuciones. Una prueba con `[Theory]` se repite con varios datos y cada repetición cuenta como un caso.

| Módulo | Pruebas | Casos |
| --- | ---: | ---: |
| Autenticación | 5 | 7 |
| Usuarios | 30 | 39 |
| Productos | 29 | 35 |
| Inventario | 42 | 50 |
| Caja | 31 | 46 |
| Ventas | 42 | 55 |
| Discrepancias | 12 | 12 |
| Notificaciones | 4 | 5 |
| Reportes programados | 18 | 29 |
| Persistencia | 1 | 6 |
| **Total** | **214** | **284** |

### Autenticación

**Archivo:** [AuthServiceTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Auth/AuthServiceTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Login_WithValidCredentials_StoresTheTokenHashFor12Hours` | Un inicio correcto guarda el hash del token con 12 horas de vigencia. | 1 |
| `Login_Rejected_ReturnsTheSameError_AndCreatesNoSession` | Contraseña incorrecta, usuario inexistente y usuario desactivado devuelven el mismo error y no crean sesión. | 3 |
| `Refresh_WithAValidSession_ReturnsNewTokens_AndKeepsTheOriginalExpiry` | Renovar entrega tokens nuevos sin extender el vencimiento original. | 1 |
| `Refresh_WhenTheRepositoryRejectsTheToken_ReturnsInvalidRefreshToken` | Un token rechazado devuelve el error de token no válido. | 1 |
| `Logout_RevokesByHash_NotByToken` | La sesión se revoca con el hash, no con el token original. | 1 |

### Usuarios

**Archivo:** [UserTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Users/UserTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Constructor_WithValidData_TrimsText` | Se quitan los espacios sobrantes de los textos. | 1 |
| `Constructor_ForNewUser_WithoutPasswordHash_Throws` | Un usuario nuevo necesita el hash de su contraseña. | 2 |
| `Constructor_WithId_AllowsNullPasswordHashToKeepTheCurrentOne` | Al editar se permite omitir el hash para conservar la contraseña. | 1 |
| `SetUsername_WhenBlank_Throws` | El nombre de usuario no puede estar vacío ni en blanco. | 2 |
| `SetEmail_WithInvalidFormat_Throws` | Se rechazan los correos con formato incorrecto. | 4 |
| `SetPasswordHash_WhenBlank_Throws` | El hash de la contraseña no puede estar en blanco. | 1 |
| `SetRole_WithUndefinedValue_Throws` | Se rechaza un rol que no existe. | 1 |
| `Setters_WhenTooLong_Throw` | Usuario, nombre, apellido y correo respetan su longitud máxima. | 1 |

**Archivo:** [UserServiceTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Users/UserServiceTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Create_WithFreeData_ReturnsNewIdAndStoresOnlyTheHash` | Crear devuelve el identificador y guarda solo el hash de la contraseña. | 1 |
| `Create_WhenFieldInUse_ReturnsTheMatchingConflict` | Un usuario o correo repetido devuelve el error de ese campo. | 2 |
| `Create_WithInvalidData_ThrowsBeforeCallingTheRepository` | Los datos inválidos se detienen antes de llegar al repositorio. | 1 |
| `Update_WithPassword_SendsItsHash` | Al cambiar la contraseña se envía su hash. | 1 |
| `Update_WithoutPassword_SendsNullHashToKeepTheCurrentOne` | Sin contraseña nueva se conserva la actual. | 1 |
| `Update_WhenFieldInUse_ReturnsTheMatchingConflict` | Editar con un usuario o correo repetido devuelve el error de ese campo. | 2 |
| `Update_WhenUserDoesNotExist_ReturnsNotFound` | Editar un usuario inexistente devuelve "no encontrado". | 1 |
| `Update_OwnUserKeepingAdminRole_Succeeds` | Un administrador puede editarse si conserva su rol. | 1 |
| `Update_OwnUserWithoutAdminRole_IsRejectedWithoutCallingTheRepository` | Un administrador no puede quitarse su rol. | 1 |
| `SetIsActive_OnAnotherUser_Succeeds` | Se puede activar o desactivar a otro usuario. | 2 |
| `SetIsActive_DeactivatingSelf_IsRejectedWithoutCallingTheRepository` | Un administrador no puede desactivarse a sí mismo. | 1 |
| `SetIsActive_WhenUserDoesNotExist_ReturnsNotFound` | Cambiar el estado de un usuario inexistente devuelve "no encontrado". | 1 |
| `GetById_WhenUserExists_ReturnsTheDetail` | Se devuelve el detalle de un usuario existente. | 1 |
| `GetById_WhenUserDoesNotExist_ReturnsNotFound` | Un usuario inexistente devuelve "no encontrado". | 1 |

**Archivo:** [UserContractsTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Users/UserContractsTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `CreateUserRequest_ToCommand_CopiesEveryField` | Los datos de alta se copian completos al comando. | 1 |
| `CreateUserRequest_WithRoleName_Deserializes` | El rol se recibe por su nombre. | 1 |
| `CreateUserRequest_WithNumericOrUnknownRole_FailsToDeserialize` | Se rechaza un rol numérico o desconocido. | 2 |
| `CreateUserRequest_WithoutRole_FailsToDeserialize` | El rol es obligatorio. | 1 |
| `UpdateUserRequest_ToCommand_KeepsNullPassword` | Una contraseña omitida sigue siendo nula en el comando. | 1 |
| `UpdateUserRequest_WithoutPassword_DeserializesWithNullPassword` | La contraseña es opcional al editar. | 1 |
| `SetUserStatusRequest_WithoutIsActive_FailsToDeserialize` | El estado es obligatorio. | 1 |
| `GetUsersQuery_ToFilters_CopiesEveryField` | Los filtros de la lista se copian completos. | 1 |

### Productos

**Archivo:** [ProductTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Products/ProductTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Constructor_WithValidData_TrimsTextAndKeepsPrice` | Se quitan los espacios sobrantes y se conserva el precio. | 1 |
| `Constructor_WithId_KeepsTheId` | Se conserva el identificador al editar. | 1 |
| `Constructor_WithInvalidData_Throws` | No se puede construir un producto sin nombre. | 1 |
| `SetName_WhenBlank_Throws` | El nombre no puede estar vacío ni en blanco. | 2 |
| `SetName_WhenTooLong_Throws` | El nombre respeta su longitud máxima. | 1 |
| `SetBarcode_WhenBlank_Throws` | El código de barras no puede estar vacío ni en blanco. | 2 |
| `SetBarcode_WhenTooLong_Throws` | El código de barras respeta su longitud máxima. | 1 |
| `SetUnitPrice_Zero_IsAllowed` | Se permite un precio de cero. | 1 |
| `SetUnitPrice_AtColumnLimit_IsAllowed` | Se permite el precio máximo exacto. | 1 |
| `SetUnitPrice_AboveColumnLimit_Throws` | Se rechaza un precio mayor al máximo. | 1 |
| `SetUnitPrice_WhenNegative_Throws` | Se rechaza un precio negativo. | 1 |
| `SetUnitPrice_WithMoreThanTwoDecimals_Throws` | Se rechaza un precio con más de dos decimales. | 1 |

**Archivo:** [ProductServiceTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Products/ProductServiceTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Create_WithFreeBarcode_ReturnsNewIdAndSendsTrimmedData` | Crear devuelve el identificador y envía los textos sin espacios sobrantes. | 1 |
| `Create_WhenBarcodeInUse_ReturnsBarcodeAlreadyExists` | Un código de barras repetido devuelve su error. | 1 |
| `Create_WithInvalidData_ThrowsBeforeCallingTheRepository` | Los datos inválidos se detienen antes de llegar al repositorio. | 1 |
| `Update_WhenProductExists_SucceedsWithTheIdFromTheRoute` | La edición usa el identificador de la ruta. | 1 |
| `Update_WhenBarcodeInUse_ReturnsBarcodeAlreadyExists` | Editar con un código repetido devuelve su error. | 1 |
| `Update_WhenProductDoesNotExist_ReturnsNotFound` | Editar un producto inexistente devuelve "no encontrado". | 1 |
| `SetIsActive_WhenProductExists_Succeeds` | Se cambia el estado de un producto existente. | 1 |
| `SetIsActive_WhenProductDoesNotExist_ReturnsNotFound` | Cambiar el estado de un producto inexistente devuelve "no encontrado". | 1 |
| `GetById_WhenProductExists_ReturnsTheDetail` | Se devuelve el detalle de un producto existente. | 1 |
| `GetById_WhenProductDoesNotExist_ReturnsNotFound` | Un producto inexistente devuelve "no encontrado". | 1 |

**Archivo:** [ProductContractsTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Products/ProductContractsTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `SaveProductRequest_ToCommand_CopiesEveryField` | Los datos del producto se copian completos al comando. | 1 |
| `SaveProductRequest_WithPrice_Deserializes` | Se lee una solicitud con precio. | 1 |
| `SaveProductRequest_WithoutPrice_FailsToDeserialize` | El precio es obligatorio. | 1 |
| `SaveProductRequest_WithValidPrice_HasNoErrors` | Se aceptan cero, un precio con decimales y el máximo. | 3 |
| `SaveProductRequest_WithInvalidPrice_ReturnsAnError` | Se rechaza un precio negativo, mayor al máximo o con tres decimales. | 3 |
| `SetProductStatusRequest_WithoutIsActive_FailsToDeserialize` | El estado es obligatorio. | 1 |
| `GetProductsQuery_ToFilters_CopiesEveryField` | Los filtros de la lista se copian completos. | 1 |

### Inventario

**Archivo:** [StockMovementTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Inventory/StockMovementTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Entry_AddsTheQuantityToThePreviousStock` | Una entrada suma la cantidad a las existencias anteriores. | 1 |
| `Entry_AtQuantityLimit_IsAllowed` | Se permite la cantidad máxima exacta. | 1 |
| `Entry_WithQuantityOutOfRange_Throws` | Se rechaza una cantidad cero, negativa o mayor al máximo. | 3 |
| `Entry_ThatWouldOverflowTheStock_Throws` | Se rechaza una entrada que desbordaría las existencias. | 1 |
| `Entry_WithoutReason_StoresNull` | En una entrada el motivo es opcional; si está vacío o en blanco se guarda como nulo. | 3 |
| `Adjustment_SetsTheActualStock_InBothDirections` | Un ajuste puede subir o bajar las existencias. | 1 |
| `Adjustment_ToZero_IsAllowed` | Se puede ajustar a cero. | 1 |
| `Adjustment_ToNegativeStock_Throws` | No se puede ajustar a una cantidad negativa. | 1 |
| `Adjustment_WithoutChange_Throws` | Se rechaza un ajuste que no cambia nada. | 1 |
| `Adjustment_WithoutReason_Throws` | En un ajuste el motivo es obligatorio. | 2 |
| `Adjustment_OfNegativeStock_SetsTheActualStock` | Un ajuste corrige existencias negativas. | 1 |
| `Entry_OnNegativeStock_AddsToIt` | Una entrada se suma a existencias negativas, aunque sigan por debajo de cero. | 2 |
| `Sale_OfMoreThanTheStock_LeavesItNegative` | Una venta mayor que las existencias las deja negativas. | 1 |
| `Movement_WithReasonTooLong_Throws` | El motivo respeta su longitud máxima. | 1 |

**Archivo:** [InventoryServiceTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Inventory/InventoryServiceTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Entry_OfSeveralProducts_SavesOneMovementPerLine_InOneTransaction` | Una entrada guarda un movimiento por producto en una sola transacción. | 1 |
| `Entry_UpdatesTheStockThenSavesTheMovement_ForEachLine` | Por cada producto se actualizan las existencias y después se guarda el movimiento. | 1 |
| `Entry_WithAMissingProduct_ReturnsNotFound_AndSavesNothing` | Con un producto inexistente no se guarda nada. | 1 |
| `Entry_WithAnInactiveProduct_ReturnsProductInactive_AndSavesNothing` | Con un producto desactivado no se guarda nada. | 1 |
| `Entry_WithAnInvalidLine_ThrowsBeforeSavingAnyLine` | Una línea inválida detiene la entrada antes de guardar. | 1 |
| `Entry_WhenTheStockChangedWithoutLock_ThrowsBeforeSavingTheMovement` | Si las existencias cambiaron sin bloqueo, falla antes de guardar el movimiento. | 1 |
| `Adjust_SetsTheActualStock_FromTheLockedStock` | El ajuste se calcula con las existencias bloqueadas. | 1 |
| `Adjust_SeveralProducts_SavesOneMovementPerLine_InOneTransaction` | Un ajuste guarda un movimiento por producto en una sola transacción. | 1 |
| `Adjust_WithALineAtTheRecordedStock_ReturnsAdjustmentWithoutChange_AndSavesNothing` | Si un producto no cambia, se devuelve su error y no se guarda nada. | 1 |
| `Adjust_WhenProductMissing_ReturnsNotFound` | Ajustar un producto inexistente devuelve "no encontrado". | 1 |
| `Adjust_WhenProductInactive_ReturnsProductInactive` | Ajustar un producto desactivado devuelve su error. | 1 |
| `GetById_WhenMovementExists_ReturnsTheDetail` | Se devuelve el detalle de un movimiento existente. | 1 |
| `GetById_WhenMovementMissing_ReturnsNotFound` | Un movimiento inexistente devuelve "no encontrado". | 1 |
| `Export_WithTheMaximumOfRows_BuildsTheFileWithAllOfThem` | Con el máximo de movimientos se genera el archivo completo. | 1 |
| `Export_WithOneRowOverTheMaximum_ReturnsReportTooLarge_AndBuildsNothing` | Con un movimiento más del máximo se devuelve su error y no se genera el archivo. | 1 |

**Archivo:** [ExcelStockMovementReportBuilderTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Inventory/ExcelStockMovementReportBuilderTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `EveryMovementType_HasItsOwnLabel` | Cada tipo de movimiento tiene su etiqueta en el Excel. | 1 |
| `Text_IsNeverAFormulaOrANumber_AndAcceptsControlCharacters` | Los textos no se convierten en fórmulas ni números. | 1 |
| `WithoutMovements_HasOnlyTheHeaders` | Sin movimientos, el archivo solo tiene los encabezados. | 1 |

**Archivo:** [InventoryContractsTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Inventory/InventoryContractsTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `RegisterEntryRequest_ToCommand_CopiesEveryLineInOrder` | Las líneas de la entrada se copian completas y en orden. | 1 |
| `RegisterEntryRequest_WithDifferentProducts_HasNoErrors` | Se acepta una entrada con productos distintos. | 1 |
| `RegisterEntryRequest_WithARepeatedProduct_ReturnsAnError` | Se rechaza un producto repetido. | 1 |
| `RegisterEntryRequest_WithANullLine_ReturnsAnError` | Se rechaza una línea nula. | 1 |
| `EntryLineRequest_WithoutAField_FailsToDeserialize` | El producto y la cantidad son obligatorios. | 2 |
| `AdjustStockRequest_ToCommand_CopiesEveryLineInOrder` | Las líneas del ajuste se copian completas y en orden. | 1 |
| `AdjustStockRequest_WithARepeatedProductOrANullLine_ReturnsAnError` | Se rechazan un producto repetido y una línea nula. | 1 |
| `AdjustmentLineRequest_WithoutAField_FailsToDeserialize` | El producto y las existencias reales son obligatorios. | 2 |
| `GetStockMovementsQuery_ToFilters_CopiesEveryField` | Los filtros del historial se copian completos. | 1 |
| `GetStockMovementsQuery_WithFromAfterTo_ReturnsAnError` | Se rechaza un rango de fechas invertido. | 1 |

### Caja

**Archivo:** [CashEntitiesTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Cash/CashEntitiesTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `CashShift_WithAValidOpeningBalance_KeepsIt` | Se aceptan cero, un monto con decimales y el máximo. | 3 |
| `CashShift_WithAnOpeningBalanceOutOfRange_Throws` | Se rechaza un monto inicial negativo o mayor al máximo. | 2 |
| `CashShift_WithMoreThanTwoDecimals_Throws` | Se rechaza un monto inicial con más de dos decimales. | 1 |
| `ExpectedCash_IsTheOpeningBalancePlusTheCashSales` | El efectivo esperado es el monto inicial más las ventas. | 1 |
| `CashClosing_DerivesTheDifferenceAndResult` | La diferencia determina si la caja está cuadrada, con faltante o con sobrante. | 3 |
| `CashClosing_WithCountedCashOutOfRange_Throws` | Se rechaza un efectivo contado negativo o mayor al máximo. | 2 |
| `CashClosing_WithMoreThanTwoDecimals_Throws` | Se rechaza un efectivo contado con más de dos decimales. | 1 |
| `OpenShiftDetail_HasExpectedCash_ButNoDifferenceOrResult` | Un turno abierto tiene efectivo esperado, pero no diferencia ni resultado. | 1 |
| `ClosedShiftDetail_DerivesDifferenceAndResult` | Un turno cerrado muestra su diferencia y resultado. | 1 |

**Archivo:** [CashServiceTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Cash/CashServiceTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Open_WithoutAnOpenShift_LocksTheRegisterThenChecksThenCreates` | Para abrir, primero se bloquea la caja, luego se comprueba y al final se crea el turno. | 1 |
| `Open_WithAnOpenShift_ReturnsShiftAlreadyOpen_AndCreatesNothing` | Con un turno abierto no se crea otro. | 1 |
| `Open_WithAnInvalidBalance_ThrowsBeforeTouchingTheDatabase` | Un monto inválido se detiene antes de usar la base. | 1 |
| `GetOpen_WithoutAnOpenShift_ReturnsNoOpenShift` | Sin turno abierto se devuelve su error. | 1 |
| `Close_ByTheOwner_ComputesExpectedDifferenceAndResult` | Quien abrió el turno lo cierra y se calculan el esperado, la diferencia y el resultado. | 3 |
| `Close_WithoutSales_ExpectsTheOpeningBalance` | Sin ventas se espera el monto inicial. | 1 |
| `Close_ByAnAdministrator_ClosesAShiftOpenedByAnotherUser` | El administrador puede cerrar el turno de otra persona. | 1 |
| `Close_ByAClerkWhoDidNotOpenIt_ReturnsNotShiftOwner_AndSavesNothing` | Un cajero no puede cerrar un turno ajeno. | 1 |
| `Close_AClosedShift_ReturnsShiftAlreadyClosed_AndSavesNothing` | Un turno cerrado no se cierra otra vez. | 1 |
| `Close_WhenTheUniqueConstraintRejectsIt_ReturnsShiftAlreadyClosed` | Si la base rechaza un cierre duplicado, se devuelve el error de turno cerrado. | 1 |
| `Close_AMissingShift_ReturnsShiftNotFound` | Cerrar un turno inexistente devuelve "no encontrado". | 1 |
| `Cut_TotalIsTheSumOfTheProducts` | El total del corte es la suma de sus productos. | 1 |
| `Cut_OfAMissingShift_ReturnsShiftNotFound` | El corte de un turno inexistente devuelve "no encontrado". | 1 |
| `GetById_WhenMissing_ReturnsShiftNotFound` | Un turno inexistente devuelve "no encontrado". | 1 |

**Archivo:** [CashContractsTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Cash/CashContractsTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `OpenCashShiftRequest_WithAValidBalance_HasNoErrors` | Se aceptan cero y el monto máximo. | 2 |
| `OpenCashShiftRequest_WithoutTheBalance_FailsToDeserialize` | El monto inicial es obligatorio. | 1 |
| `CloseCashShiftRequest_WithoutTheCountedCash_FailsToDeserialize` | El efectivo contado es obligatorio. | 1 |
| `AmountRequests_OutOfRangeOrWithThreeDecimals_ReturnAnError` | Se rechazan montos negativos, mayores al máximo o con tres decimales. | 3 |
| `GetCashCutQuery_OfAShift_HasNoErrors` | Se acepta un corte por turno. | 1 |
| `GetCashCutQuery_OfAPeriod_HasNoErrors` | Se acepta un corte por periodo. | 1 |
| `GetCashCutQuery_WithoutExactlyAShiftOrAFullPeriod_ReturnsAnError` | Se rechaza un corte sin parámetros, con turno y periodo, con periodo incompleto o con fechas invertidas. | 5 |
| `GetCashShiftsQuery_WithFromAfterTo_ReturnsAnError` | Se rechaza un rango de fechas invertido. | 1 |

### Ventas

**Archivo:** [SaleEntitiesTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Sales/SaleEntitiesTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Sale_TotalIsTheSumOfTheItems_AndChangeTheRest` | El total es la suma de las partidas y el cambio es lo restante. | 1 |
| `Sale_WithExactAmount_HasNoChange` | Con el importe exacto no hay cambio. | 1 |
| `Sale_WithAnAmountBelowTheTotal_Throws` | El importe recibido debe cubrir el total. | 1 |
| `Sale_WithAnAmountOutOfRange_Throws` | Se rechaza un importe negativo o mayor al máximo. | 2 |
| `Sale_WithATotalAboveTheLimit_Throws` | Se rechaza un total mayor al máximo. | 1 |
| `Sale_WithoutItems_OrWithTooMany_Throws` | Una venta necesita al menos un producto y no puede pasar del máximo. | 1 |
| `Sale_WithARepeatedProduct_Throws` | No se permite un producto repetido. | 1 |
| `SaleItem_WithQuantityOutOfRange_Throws` | Se rechaza una cantidad cero o mayor al máximo. | 2 |
| `SaleItem_WithAPriceOfThreeDecimals_Throws` | Se rechaza un precio con tres decimales. | 1 |
| `StockMovementSale_TakesTheQuantityOut_AndKeepsTheSale` | El movimiento descuenta la cantidad y conserva su venta. | 1 |
| `Sale_WithoutAnId_Throws` | La venta necesita su identificador. | 1 |
| `FitToShift_MovesAnImpossibleTimeToTheClosestLimit` | Una hora fuera del turno se mueve al límite más cercano. | 7 |
| `EntryAndAdjustment_HaveNoSale` | Las entradas y los ajustes no tienen una venta asociada. | 1 |

**Archivo:** [SaleServiceTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Sales/SaleServiceTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Register_LocksTheShiftThenTheProducts_ThenWritesSaleItemsAndMovements` | Se bloquea el turno, después los productos, y al final se guardan la venta, las partidas y los movimientos. | 1 |
| `Register_ChargesThePriceOfTheLockedRow_AndLinksTheMovementsToTheSale` | Se cobra el precio guardado en la base y los movimientos quedan unidos a la venta. | 1 |
| `Register_AllTheStock_LeavesItAtZero` | Se pueden vender todas las existencias. | 1 |
| `Register_WithoutAnOpenShift_ReturnsNoOpenShift_AndLocksNoProduct` | Sin turno abierto no se vende ni se bloquean productos. | 1 |
| `Register_WhenTheShiftClosedWhileWaitingForTheLock_ReturnsNoOpenShift` | Si el turno se cierra mientras se espera el bloqueo, no se vende. | 1 |
| `Register_AMissingProduct_ReturnsProductNotFound_AndWritesNothing` | Con un producto inexistente no se guarda nada. | 1 |
| `Register_AnInactiveProduct_ReturnsProductInactive_AndWritesNothing` | Con un producto desactivado no se guarda nada. | 1 |
| `Register_MoreThanTheStock_ReturnsInsufficientStock_WithTheProduct_AndWritesNothing` | Sin existencias suficientes se indica el producto y no se guarda nada. | 1 |
| `Register_WhenThePriceChanged_ReturnsTotalChanged_AndWritesNothing` | Si el total ya no coincide, no se guarda nada. | 1 |
| `Register_WithAnAmountBelowTheTotal_ReturnsAmountReceivedTooLow_AndWritesNothing` | Con un importe insuficiente no se guarda nada. | 1 |
| `Register_WhenTheStockChangedWithoutALock_Throws_SoTheTransactionRollsBack` | Si las existencias cambiaron sin bloqueo, se lanza un error para revertir la transacción. | 1 |
| `Register_ThatLeavesOneProductAtZero_NamesIt` | El aviso incluye el nombre del producto agotado. | 1 |
| `Register_ThatLeavesProductsAtZero_NotifiesTheAdministratorsOnce` | Si se agotan varios productos, se envía un solo aviso. | 1 |
| `Register_ThatLeavesStock_OrThatFails_NotifiesNobody` | No se avisa si quedan existencias o si la venta falla. | 1 |
| `RegisterOffline_LocksTheShiftThenTheProducts_EvenIfTheShiftClosed` | La venta sin conexión bloquea el turno y después los productos, aunque el turno esté cerrado. | 1 |
| `RegisterOffline_NotifiesTheProductsItRanOutOf_NotTheOnesAlreadyOut` | Se avisa de los productos que se agotaron, no de los que ya lo estaban. | 1 |
| `RegisterOffline_OfAnotherSeller_WithoutBeingAdministrator_LocksNothing` | Sin ser administrador no se envía la venta de otro usuario ni se bloquea nada. | 1 |
| `GetById_WhenMissing_ReturnsSaleNotFound` | Una venta inexistente devuelve "no encontrado". | 1 |

**Archivo:** [SaleContractsTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Sales/SaleContractsTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `RegisterSaleRequest_Valid_HasNoErrors_AndMapsToTheCommand` | Una solicitud válida se acepta y se copia al comando. | 1 |
| `RegisterSaleRequest_WithARepeatedProduct_ReturnsAnError` | Se rechaza un producto repetido. | 1 |
| `RegisterSaleRequest_WithAnInvalidAmount_ReturnsAnError` | Se rechaza un importe negativo, con tres decimales o mayor al máximo. | 3 |
| `RegisterSaleRequest_WithoutARequiredValue_FailsToDeserialize` | El identificador, el importe recibido, el total esperado y la cantidad son obligatorios. | 4 |
| `GetSalesQuery_WithFromAfterTo_ReturnsAnError` | Se rechaza un rango de fechas invertido. | 1 |

**Archivo:** [ScanRelayTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Sales/ScanRelayTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Publish_WithoutListener_ReturnsFalse` | Sin una computadora escuchando, el código no se entrega ni se guarda para después. | 1 |
| `Publish_ReachesOnlyTheSameUser` | El código llega solo al mismo usuario. | 1 |
| `Publish_ReachesTheNewestListener_AndThePreviousOneWhenItCloses` | Recibe la conexión más reciente y, al cerrarse, la anterior. | 1 |
| `Publish_AfterAnOlderScreenReconnects_StillReachesTheNewestScreen` | Una pantalla anterior que se reconecta conserva su lugar. | 1 |

**Archivo:** [ScanStreamTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Sales/ScanStreamTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Stream_StartsWithReady_AndEndsWhenItsLifetimeEnds` | La conexión avisa que está lista y termina sin error al acabar su duración. | 1 |
| `Stream_SendsPings_WhileNothingIsScanned` | Sin códigos se envían señales de vida, y un código posterior llega. | 1 |

### Discrepancias

**Archivo:** [StockCountTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/StockCounts/StockCountTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `StockCount_WithoutProducts_Throws` | Un conteo necesita al menos un producto. | 1 |
| `StockCount_WithMoreProductsThanTheLimit_Throws` | No se superan los 5,000 productos por conteo. | 1 |
| `StockCount_WithARepeatedProduct_Throws` | Un producto no se repite en el conteo. | 1 |
| `StockCountItem_CanExpectNegativeStock_ButNotCountIt` | Se pueden esperar existencias negativas, pero no contarlas. | 1 |

**Archivo:** [StockCountServiceTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/StockCounts/StockCountServiceTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Register_LocksTheRegisterBeforeCheckingTheShift_AndSavesTheLockedStockAsExpected` | Se bloquea la caja antes de revisar el turno y se comparan las existencias bloqueadas. | 1 |
| `Register_WithAnOpenShift_ReturnsConflict_AndLocksNoProduct` | Con un turno abierto no se bloquean productos ni se guarda nada. | 1 |
| `Register_WithAMissingOrInactiveProduct_Fails_AndSavesNothing` | Un producto inexistente o inactivo rechaza el conteo. | 1 |
| `Resolve_WithAndWithoutAdjustment_LinksEachMovementToItsItem_InOneTransaction` | Cada ajuste queda enlazado a su diferencia en una sola transacción. | 1 |
| `Resolve_WithAnInvalidLine_ReturnsItsError_AndWritesNothing` | Una línea sin diferencia pendiente o no contada rechaza todas. | 1 |
| `Resolve_WhenTheAdjustmentIsRejected_ReturnsItsError_AndResolvesNothing` | Si el ajuste se rechaza, la diferencia sigue pendiente. | 1 |
| `Resolve_WhenTheItemChangedWithoutLock_Throws_SoTheAdjustmentIsRolledBack` | Si la diferencia cambió, se lanza un error que revierte el ajuste. | 1 |
| `Resolve_AMissingCount_ReturnsNotFound` | Un conteo inexistente se informa. | 1 |

### Notificaciones

**Archivo:** [WebPushNotifierTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Notifications/WebPushNotifierTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Notify_SendsOneEncryptedMessageToEachSubscription` | Se envía un mensaje cifrado a cada suscripción. | 1 |
| `Notify_RemovesAnExpiredSubscription_AndKeepsSendingToTheRest` | Una suscripción vencida (`404` o `410`) se borra y se sigue con las demás. | 2 |
| `Notify_WhenThePushServiceFails_DoesNotThrow_NorRemoveTheSubscription` | Si falla el servicio, no se lanza un error ni se borra la suscripción. | 1 |
| `Notify_WithoutKeys_SendsNothing_AndHasNoPublicKey` | Sin claves configuradas no se envía nada. | 1 |

### Reportes programados

**Archivo:** [ReportCalendarTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Reports/ReportCalendarTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `NextRun_ReturnsTheNextPeriodStart` | La próxima ejecución es el inicio del siguiente día, semana o mes. | 3 |
| `NextRun_AtTheEdgeOfAPeriod_ReturnsTheFollowingStart` | Justo al empezar un periodo se devuelve el siguiente; un minuto antes, el que está por empezar. | 3 |
| `PendingPeriod_CoversEveryCompletePeriodNotSent` | El reporte cubre el periodo anterior y, si se omitieron ejecuciones, todos los periodos completos pendientes. | 5 |
| `Daily_WhenMidnightIsSkippedOrRepeated_LeavesNoGaps` | Los cambios de horario a medianoche no dejan huecos entre periodos. | 1 |

**Archivo:** [ReportRunServiceTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Reports/ReportRunServiceTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Run_WithNothingDue_SendsNothing` | Sin programaciones vencidas no se envía nada. | 1 |
| `Run_SendsThePeriodToTheAdministrators_AndMovesTheNextRun` | Se envía el periodo a los administradores y avanza la próxima ejecución. | 1 |
| `Run_OfOneDay_NamesThatDay_AndSaysHowManyMovementsItHas` | El correo de un solo día indica esa fecha y cuántos movimientos hubo, o que no hubo. | 2 |
| `Run_WhenTheFirstAttemptFails_SendsOnTheSecond` | Si falla el primer intento, se envía en el segundo. | 1 |
| `Run_WhenBothAttemptsFail_SavesTheFailure_AndKeepsTheNextRun` | Si fallan los dos, se guarda el fallo y el reporte sigue pendiente. | 1 |
| `Run_WhenOneFails_StillSendsTheOthers` | El fallo de una programación no detiene las demás. | 1 |
| `Run_WhenTheScheduleIsTaken_SkipsIt` | Se salta una programación que ya procesa otra ejecución. | 1 |
| `Run_WithoutActiveAdministrators_SavesTheFailure` | Sin administradores activos se guarda un fallo. | 1 |
| `Run_WhenTheReportIsTooLarge_SavesThatError` | Un reporte demasiado grande guarda ese error. | 1 |
| `Run_WithAnUnexpectedError_SavesAGenericMessage` | Un error inesperado guarda un mensaje genérico. | 1 |

**Archivo:** [BrevoReportEmailSenderTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Reports/BrevoReportEmailSenderTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `Send_PostsTheEmailWithItsAttachment` | Se envía a Brevo el correo con su archivo adjunto. | 1 |
| `Send_WhenBrevoRejectsIt_ThrowsASafeMessage` | Un rechazo de Brevo produce un mensaje sin datos sensibles. | 3 |
| `Send_WhenBrevoDoesNotAnswer_ThrowsASafeMessage` | Si Brevo no responde, el mensaje tampoco expone datos. | 1 |
| `Send_WithoutConfiguration_ThrowsAndCallsNothing` | Sin configuración se informa el fallo y no se llama a Brevo. | 1 |

### Persistencia

**Archivo:** [SqlHelperTests.cs](../../Inventory.System.Backend/Inventory.System.Tests/Unit/Persistence/SqlHelperTests.cs)

| Prueba | Qué comprueba | Casos |
| --- | --- | ---: |
| `EscapeLike_EscapesWildcardsAndSkipsBlank` | El texto de búsqueda se limpia: lo vacío se ignora y los caracteres `%`, `_` y `\` se tratan como texto. | 6 |

## Frontend

Usan el ejecutor de pruebas de Node.js. Revisan cálculos, reglas de los formularios, manejo de sesión y llamadas a la API con respuestas simuladas. No abren un navegador ni prueban los componentes visuales.

| Módulo | Pruebas |
| --- | ---: |
| Sesión y peticiones | 13 |
| Usuarios | 7 |
| Productos y listas | 16 |
| Inventario | 15 |
| Caja | 13 |
| Ventas | 15 |
| Ventas sin conexión | 26 |
| Teléfono como lector | 18 |
| Discrepancias | 11 |
| Notificaciones | 3 |
| Colores | 4 |
| Inicio | 1 |
| Reportes programados | 5 |
| **Total** | **147** |

### Sesión y peticiones

**Archivo:** [apiFetch.test.mjs](../../Inventory.System.Frontend/tests/apiFetch.test.mjs)

| Prueba | Qué comprueba |
| --- | --- |
| `several 401 share one refresh and every request is retried` | Varias respuestas `401` comparten una sola renovación y todas las peticiones se repiten. |
| `a login 401 is returned without refreshing` | Un `401` al iniciar sesión no intenta renovar. |
| `a rejected refresh is retried once, for the tab that lost the rotation` | Una renovación rechazada se intenta una vez más, por si otra pestaña ya renovó. |
| `two rejections end the session and drop the token` | Dos rechazos terminan la sesión y borran el token. |
| `a 429 on refresh fails the request but keeps the session` | Un `429` al renovar falla la petición, pero conserva la sesión. |
| `a 500 on refresh fails the request but keeps the session` | Un `500` al renovar falla la petición, pero conserva la sesión. |

**Archivo:** [authApi.test.mjs](../../Inventory.System.Frontend/tests/authApi.test.mjs)

| Prueba | Qué comprueba |
| --- | --- |
| `login sends the credentials and keeps the token` | Iniciar sesión envía las credenciales y conserva el token. |
| `login explains a 401` | Se explica un `401`. |
| `login explains a 429` | Se explica un `429`. |
| `login explains a 500` | Se explica un `500`. |
| `login without connection gives a readable message` | Sin conexión se muestra un mensaje claro. |
| `logout drops the token once the API confirms` | El token se borra cuando la API confirma el cierre. |
| `a failed logout keeps the session, because the cookie is still valid` | Si falla el cierre, se conserva la sesión porque la cookie sigue vigente. |

### Usuarios

**Archivo:** [usersApi.test.mjs](../../Inventory.System.Frontend/tests/usersApi.test.mjs)

| Prueba | Qué comprueba |
| --- | --- |
| `getUsers sends search, role and status in the URL and leaves out empty filters` | La lista envía los filtros y omite los vacíos. |
| `getUser asks for one user by id` | Se consulta un usuario por su identificador. |
| `create, update and status send JSON with their method` | Crear, editar y cambiar el estado envían JSON con el método correcto. |
| `a duplicated email keeps the API code so the form can mark the field` | Un correo repetido conserva su código para marcar el campo. |
| `a 403 explains the missing permission` | Un `403` explica que falta permiso. |
| `an empty password on edit is not sent, so the API keeps the current one` | Una contraseña vacía al editar no se envía. |
| `a new password on edit is sent` | Una contraseña nueva al editar sí se envía. |

### Productos y listas

**Archivo:** [productsApi.test.mjs](../../Inventory.System.Frontend/tests/productsApi.test.mjs)

| Prueba | Qué comprueba |
| --- | --- |
| `the query string leaves out empty filters` | Los filtros vacíos no se envían. |
| `the query string escapes the search text` | El texto de búsqueda se codifica en la URL. |
| `getProducts sends the filters in the URL and returns the page` | La lista envía los filtros y devuelve la página. |
| `create, update and status send JSON with their method` | Crear, editar y cambiar el estado envían JSON con el método correcto. |
| `a business error keeps the API message and code` | Un error de negocio conserva el mensaje y el código de la API. |
| `a validation error does not show the English title of the API` | Un error de validación no muestra el título en inglés. |
| `a 403 without body explains the missing permission` | Un `403` sin contenido explica que falta permiso. |
| `a server error shows the generic message of the API` | Un error del servidor muestra el mensaje genérico. |
| `no connection becomes a readable ApiError` | La falta de conexión se convierte en un error legible. |
| `a cancelled request rejects with the abort, not as a connection error` | Una petición cancelada no se confunde con falta de conexión. |

**Archivo:** [pagination.test.mjs](../../Inventory.System.Frontend/tests/pagination.test.mjs)

| Prueba | Qué comprueba |
| --- | --- |
| `an empty page after the first one is past the last page` | Una página vacía después de la primera indica que se pasó de la última. |
| `changing the page keeps the order` | Cambiar de página conserva el orden. |
| `sorting goes back to the first page` | Ordenar regresa a la primera página. |
| `clearing the sort removes the order` | Quitar el orden lo elimina de la consulta. |

**Archivo:** [camera.test.mjs](../../Inventory.System.Frontend/tests/camera.test.mjs)

| Prueba | Qué comprueba |
| --- | --- |
| `without https the camera never opens, whatever the error` | Sin HTTPS se explica que la cámara no puede abrirse. |
| `each camera failure explains what to do` | Cada falla de la cámara indica qué hacer. |

### Inventario

**Archivo:** [inventoryApi.test.mjs](../../Inventory.System.Frontend/tests/inventoryApi.test.mjs)

| Prueba | Qué comprueba |
| --- | --- |
| `the date range is sent as local midnights, with the last day exclusive` | El rango se envía como medianoches locales, con el extremo final excluido. |
| `an open end of the range is left out` | Un extremo sin fecha se omite. |
| `getStockMovements sends the filters in the URL and leaves out empty ones` | El historial envía los filtros y omite los vacíos. |
| `getStockMovement asks for one movement by id` | Se consulta un movimiento por su identificador. |
| `the export sends the filters and the time zone without the page, and resolves to the file` | La exportación envía los filtros y la zona horaria, sin la página, y devuelve el archivo. |
| `an export that is too large shows the message of the API` | Una exportación demasiado grande muestra el mensaje de la API. |
| `entries and adjustments are posted as JSON` | Las entradas y los ajustes se envían como JSON. |
| `an adjustment without change keeps the API code and message` | Un ajuste sin cambios conserva el código y el mensaje con el producto. |
| `a 403 explains the missing permission` | Un `403` explica que falta permiso. |
| `a new product adds a line with one unit` | Un producto nuevo agrega una línea con una unidad. |
| `a product already in the entry gets one more unit instead of a second line` | Repetir un producto suma una unidad en lugar de otra línea. |
| `the quantity does not pass the API limit when scanning again` | La cantidad no supera el límite al escanear de nuevo. |
| `the entry request drops the product names and a blank reason` | La solicitud no incluye los nombres ni un motivo en blanco. |
| `a product already in the adjustment keeps its line and what was typed` | Repetir un producto en el ajuste conserva su línea y lo escrito. |
| `the adjustment request sends only the product and its actual stock, zero included` | La solicitud del ajuste solo incluye el producto y su cantidad real, aunque sea cero. |

### Caja

**Archivo:** [cash.test.mjs](../../Inventory.System.Frontend/tests/cash.test.mjs)

| Prueba | Qué comprueba |
| --- | --- |
| `the expected cash is the opening balance plus the cash sales` | El efectivo esperado es el monto inicial más las ventas. |
| `counted equal to expected is balanced, even when floating point sums are inexact` | Los centavos se comparan con exactitud para reconocer una caja cuadrada. |
| `less cash than expected is a shortage, more is a surplus` | Menos efectivo es faltante y más es sobrante. |
| `a shift without sales expects the opening balance` | Sin ventas se espera el monto inicial. |
| `amounts with more than two decimals are rejected, as in the API` | Se rechazan montos con más de dos decimales. |
| `getOpenCashShift answers null when the API says there is no open shift` | Sin turno abierto se devuelve nulo. |
| `getOpenCashShift keeps any other error` | Cualquier otro error se conserva. |
| `getOpenCashShift returns the open shift` | Se devuelve el turno abierto. |
| `opening and closing are posted as JSON` | La apertura y el cierre se envían como JSON. |
| `getCashShifts sends status and the opening days as instants, with the last day exclusive` | El historial envía el estado y las fechas de apertura. |
| `getCashShifts leaves out an empty status` | Un estado vacío se omite. |
| `getCashShift asks for one shift by id` | Se consulta un turno por su identificador. |
| `getCashCut asks for a shift or for a period, never both` | El corte se pide por turno o por periodo, nunca por ambos. |

### Ventas

**Archivo:** [sales.test.mjs](../../Inventory.System.Frontend/tests/sales.test.mjs)

| Prueba | Qué comprueba |
| --- | --- |
| `a new product adds a line with one unit and its price and stock` | Un producto nuevo agrega una línea con una unidad, su precio y sus existencias. |
| `a product already in the sale gets one more unit instead of a second line` | Repetir un producto suma una unidad en lugar de otra línea. |
| `quantities can be set and lines removed` | Se pueden cambiar cantidades y quitar productos. |
| `a quantity above the known stock is flagged` | Se marca una cantidad mayor a las existencias conocidas. |
| `a negative stock is shown as nothing left to sell` | Unas existencias negativas se muestran como nada disponible para vender. |
| `the total is exact even when floating point sums are not` | El total es exacto en centavos. |
| `the change is received minus total, and null while it does not cover it` | El cambio es lo recibido menos el total, y es nulo si no alcanza. |
| `the sale is checked with the same rules as the API` | La pantalla valida con las mismas reglas que la API. |
| `the request sends quantities and the shown total, never prices` | Se envían las cantidades y el total mostrado, nunca los precios. |
| `refreshing keeps quantities and takes the current price and stock` | Actualizar conserva las cantidades y toma el precio y las existencias actuales. |
| `registerSale posts the sale as JSON` | La venta se envía como JSON. |
| `a changed total keeps the API code so the screen can reload the prices` | Si cambió el total, se conserva el código para recargar los precios. |
| `getSales sends the filters and the days as instants, with the last day exclusive` | El historial envía los filtros y las fechas. |
| `getSales leaves out an empty user` | Un usuario vacío se omite. |
| `getSale asks for one sale by id, and a clerk gets the permission message` | Se consulta una venta por su identificador, y sin permiso se muestra el mensaje correspondiente. |

### Ventas sin conexión

**Archivo:** [offline.test.mjs](../../Inventory.System.Frontend/tests/offline.test.mjs)

| Prueba | Qué comprueba |
| --- | --- |
| `only a request without an answer, or a gateway error, means there is no connection` | Solo la falta de respuesta o un error de la puerta de enlace cuentan como falta de conexión. |
| `a request that never answers counts as no connection` | Una petición que nunca responde cuenta como falta de conexión. |
| `the remembered user can work offline for 12 hours since the last contact with the server` | El último usuario puede trabajar 12 horas desde el último contacto con el servidor. |
| `the stock to sell is the one of the catalog without the pending sales` | Las existencias para vender son las del catálogo menos las ventas pendientes. |
| `each answer says if the queue stops, goes on, or the sale will never be accepted` | Cada respuesta indica si el envío se detiene, sigue o la venta nunca se aceptará. |
| `a user sends only their sales, in order, and an administrator sends all` | Cada usuario envía solo sus ventas, en orden; un administrador envía todas. |
| `a sale leaves the queue only after the server has it, and takes its units from the catalog` | Una venta sale de la cola solo cuando el servidor la tiene, y descuenta sus piezas del catálogo. |
| `a sale the server refuses stays with its error and does not hold the others` | Una venta rechazada conserva su error y no retiene a las demás. |
| `without a connection the queue stops and nothing changes` | Sin conexión el envío se detiene y la cola no cambia. |
| `only the fields of the API are sent` | Solo se envían los campos de la API. |
| `a sale the server answers is registered and never saved as pending` | Una venta confirmada no se guarda como pendiente. |
| `a sale without an answer is saved as pending` | Una venta sin respuesta se guarda como pendiente. |
| `a sale the server refuses is not saved` | Una venta que el servidor rechaza no se guarda. |
| `when it is known that there is no connection the sale is saved at once` | Si ya se sabe que no hay conexión, la venta se guarda de inmediato. |
| `a sale the device could not save is never shown as charged` | Una venta que no se pudo guardar nunca se muestra como cobrada. |
| `without a connection the sale needs a known shift and the stock of this device` | Sin conexión se exigen un turno conocido y existencias en el dispositivo. |
| `the pending sale keeps its id, seller, shift, time and the price that was charged` | La venta pendiente conserva su identificador, vendedor, turno, hora y precio cobrado. |
| `only the sales the user can still send keep them signed in, so somebody else can come to fix the others` | Cerrar sesión se impide solo con ventas propias sin error. |
| `any pending sale of the shift keeps it open, whoever made it` | Cualquier venta pendiente del turno impide cerrarlo. |

**Archivo:** [serviceWorker.test.mjs](../../Inventory.System.Frontend/tests/serviceWorker.test.mjs)

| Prueba | Qué comprueba |
| --- | --- |
| `the build fails when sw.js has no place for its files` | La compilación falla si `sw.js` no tiene dónde recibir la lista de archivos. |
| `installing saves every built file, and activating removes only the old caches of the app` | Al instalarse guarda todos los archivos y al activarse borra solo las copias viejas de la aplicación. |
| `a page comes from the network while there is one, so an update is never hidden` | Con conexión, la página viene de la red y las actualizaciones se ven. |
| `without an answer, with a slow one or with a server error, the page is the saved one` | Sin respuesta, con una lenta o con un error del servidor se usa la página guardada. |
| `the built files come from the cache` | Los archivos de la compilación salen de la copia. |
| `the API, other sites, other methods and unknown files are left to the browser` | La API, otros sitios, otros métodos y archivos desconocidos no pasan por la copia. |
| `in development nothing is intercepted` | En desarrollo no se intercepta nada. |

### Teléfono como lector

**Archivo:** [scans.test.mjs](../../Inventory.System.Frontend/tests/scans.test.mjs)

| Prueba | Qué comprueba |
| --- | --- |
| `an event split in several chunks is read once` | Un evento partido en fragmentos se lee una vez. Son dos pruebas, una por tipo de salto de línea. |
| `several events in one chunk are read in order, and one cut by the end is dropped` | Varios eventos juntos se leen en orden, y uno incompleto se descarta. |
| `only scan events reach the sale` | Solo los códigos llegan a la venta. |
| `a closed connection opens again` | Una conexión cerrada se abre de nuevo. |
| `a screen keeps its place when it connects again` | Al reconectarse, la pantalla envía la hora en que se abrió. |
| `a silent connection is cancelled and opened again` | Una conexión sin señales se cancela y se abre de nuevo. |
| `failures wait longer each time and ready resets the wait` | Cada fallo espera más, y conectarse reinicia la espera. |
| `an expired token is renewed once` | Un token vencido se renueva una sola vez. |
| `a lost session stops listening` | Sin sesión válida se deja de escuchar. |
| `a user without permission stops listening` | Sin permiso se deja de escuchar. |
| `leaving the screen cancels the open connection and any wait` | Salir de la pantalla cancela la conexión y las esperas. |
| `a barcode counts again only after it leaves the camera` | Un código vuelve a contar solo después de dejar de verse. |
| `two barcodes in view do not count again and again` | Dos códigos a la vista no se cuentan una y otra vez. |
| `a barcode is sent once, even when the connection fails` | Un código se envía una sola vez, aunque falle la red. |
| `a barcode that waited too long is cancelled, so it cannot reach the next sale` | Un envío que tarda demasiado se cancela. |
| `a barcode is not sent after a session renewal that took too long` | Si renovar la sesión tarda demasiado, el código ya no se envía. |
| `a lost answer does not say that the barcode failed` | Si se pierde la respuesta, no se afirma que el envío falló. |

### Discrepancias

**Archivo:** [stockCounts.test.mjs](../../Inventory.System.Frontend/tests/stockCounts.test.mjs)

| Prueba | Qué comprueba |
| --- | --- |
| `an empty quantity is not counted, and zero is` | Un campo vacío no cuenta como cero. |
| `the summary and the request only include the counted products still listed` | El resumen y la solicitud solo incluyen productos contados que siguen activos. |
| `a count with an invalid quantity is refused and names the product` | Una cantidad negativa, con decimales o demasiado grande impide terminar el conteo, y el mensaje indica el producto. |
| `products are searched by name without accents or by barcode` | Se busca por nombre sin acentos o por código. |
| `a damaged draft is ignored` | Un borrador dañado se ignora. |
| `getActiveProducts asks for every page and lists each product once` | Se cargan todas las páginas sin repetir productos. |
| `the list of counts sends its filters, false included` | La lista envía sus filtros, incluido el valor falso. |
| `counts and resolutions are posted as JSON` | Los conteos y las resoluciones se envían como JSON. |
| `the suggested stock applies the difference to the current stock and never goes below zero` | La cantidad sugerida aplica la diferencia a las existencias actuales y nunca es negativa. |
| `resolving without an adjustment sends an explicit null` | Resolver sin ajuste envía un nulo explícito. |
| `the status of an item comes from its difference and its resolution` | El estado se deriva de la diferencia y su resolución. |

### Notificaciones

**Archivo:** [notifications.test.mjs](../../Inventory.System.Frontend/tests/notifications.test.mjs)

| Prueba | Qué comprueba |
| --- | --- |
| `a base64url key becomes its bytes, with or without padding` | Una clave en base64url se convierte a bytes, con o sin relleno. |
| `a 65 byte VAPID public key keeps its length` | Una clave pública de 65 bytes conserva su longitud. |
| `the public key, subscribe and unsubscribe call the API` | Obtener la clave, suscribirse y cancelar llaman a la API. |

### Colores

**Archivo:** [theme.test.mjs](../../Inventory.System.Frontend/tests/theme.test.mjs)

| Prueba | Qué comprueba |
| --- | --- |
| `colors are written only in theme.ts` | Ningún otro archivo de `src` tiene colores escritos. |
| `every color variable used in the styles exists, and every color is used` | Los estilos solo usan colores definidos y no sobra ninguno. |
| `the browser bar and the installed app use the colors of the theme` | `index.html` y el manifest coinciden con el tema. |
| `the text of every state can be read on its background` | Los textos de éxito, advertencia y error tienen contraste de al menos 4.5:1 con su fondo. |

### Inicio

**Archivo:** [dashboard.test.mjs](../../Inventory.System.Frontend/tests/dashboard.test.mjs)

| Prueba | Qué comprueba |
| --- | --- |
| `the summary is requested with the time zone of the browser` | El resumen se pide con la zona horaria del navegador. |

### Reportes programados

**Archivo:** [reportSchedules.test.mjs](../../Inventory.System.Frontend/tests/reportSchedules.test.mjs)

| Prueba | Qué comprueba |
| --- | --- |
| `the list is returned as a single page` | La lista se entrega como una sola página. |
| `create and update send the frequency and the browser time zone` | Crear y editar envían la frecuencia y la zona horaria del navegador. |
| `status sends only isActive` | El cambio de estado solo envía `isActive`. |
| `a frequency in use keeps the API code so the form can mark the field` | Una frecuencia repetida conserva el código de la API para marcar el campo. |
| `the next run shows the local day of the schedule, and a dash when it is inactive` | La próxima ejecución muestra el día local de la programación, o un guion si está inactiva. |

# Reportes programados de movimientos: plan de implementación

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** enviar por correo a los administradores activos el Excel de movimientos, con frecuencia diaria, semanal o mensual.

**Architecture:** GitHub Actions llama una vez al día a `POST /api/report-schedules/run`. La API busca las programaciones vencidas, genera cada Excel con `IInventoryService`, lo envía por la API HTTP de Brevo y avanza `next_run_at`. Una pantalla nueva administra las programaciones.

**Tech Stack:** .NET 10, Npgsql con funciones SQL, Flyway, React, Ant Design, GitHub Actions y Brevo. Sin dependencias nuevas.

**Spec:** [docs/CURRENT_TASK.md](../../CURRENT_TASK.md)

## Global Constraints

- Expresiones: diaria `0 0 * * *`, semanal `0 0 * * 1`, mensual `0 0 1 * *`. `report_type` es `StockMovements` y `parameters` queda `NULL`.
- Dos intentos por reporte. `last_error` admite 500 caracteres y nunca contiene claves ni correos. Tampoco se registran en el log.
- Solo el administrador usa las programaciones. El endpoint `run` no usa sesión: exige la cabecera `X-Report-Key`.
- Comentarios del código en inglés; textos de la interfaz, errores y documentación en español.
- `CancellationToken` solo en lecturas pesadas. Los repositorios capturan solo `23505`.
- Modelos en `Application/Common/Models/ReportModels`; contratos en `Api/Contracts/ReportSchedules`.
- Compilar y probar con `--artifacts-path` apuntando a una carpeta temporal, porque Visual Studio bloquea `bin/`. Abajo, `dotnet test` siempre lo incluye.
- Commits locales, sin `Co-Authored-By` ni otra atribución. No hacer push.

## Review Focus

1. Medianoche inexistente o repetida por el cambio de horario: no falla ni deja huecos entre periodos (tarea 2).
2. Activar una programación que ya está activa: no pierde el periodo pendiente (tarea 3).
3. El administrador edita la programación mientras se ejecuta: el fallo anterior no pisa la nueva configuración (tarea 5).
4. GitHub corta la conexión a mitad del envío: la ejecución termina y no repite el correo (tarea 5).
5. No queda ningún administrador activo: se guarda un fallo claro, no un envío vacío (tarea 4).

## Archivos

| Capa | Archivos |
| --- | --- |
| Base | La migración `V20261208104448041807__…` (sin aplicar) y 10 funciones `R__*.sql` |
| Domain | `Enums/ReportFrequency.cs`, `Entities/ReportCalendar.cs` |
| Application | `Common/Models/ReportModels/*`, `Common/Enums/SaveReportScheduleResult.cs`, `Common/Errors/ReportScheduleErrors.cs`, `Interfaces/Persistence/IReportScheduleRepository.cs`, `Interfaces/Reports/IReportEmailSender.cs`, `Interfaces/Services/IReportScheduleService.cs`, `Interfaces/Services/IReportRunService.cs` y sus servicios |
| Infrastructure | `Persistence/Repositories/ReportScheduleRepository.cs`, `Services/BrevoReportEmailSender.cs`, `Options/BrevoOptions.cs` |
| Api | `Controllers/ReportSchedulesController.cs`, `Contracts/ReportSchedules/ReportScheduleContracts.cs`, `Options/ReportRunOptions.cs` |
| Frontend | `features/reports/*`, `shared/types/report.types.ts`, `InventoryApp.tsx` |
| CI | `.github/workflows/scheduled-reports.yml` |

---

### Task 1: Esquema y funciones SQL

**Files:** modificar la migración `V20261208104448041807__alter_report_schedules_next_run_and_last_failure.sql`; crear las funciones con `tools/new-sql.sh function NOMBRE`.

**Produces:**

| Función | Devuelve |
| --- | --- |
| `get_report_schedules()` | filas `id, user_id, cron_expression, time_zone, is_active, next_run_at, last_failed_at, last_error`, por `created_at` |
| `get_report_schedule_by_id(p_id UUID)` | la misma fila |
| `create_report_schedule(p_user_id INT, p_report_type VARCHAR, p_cron_expression VARCHAR, p_time_zone VARCHAR, p_next_run_at TIMESTAMPTZ)` | `UUID` |
| `update_report_schedule(p_id UUID, p_cron_expression VARCHAR, p_time_zone VARCHAR, p_next_run_at TIMESTAMPTZ)` | `BOOLEAN`; borra el fallo |
| `set_report_schedule_is_active(p_id UUID, p_is_active BOOLEAN, p_next_run_at TIMESTAMPTZ)` | `BOOLEAN`; borra el fallo |
| `get_due_report_schedule_ids(p_now TIMESTAMPTZ)` | `TABLE (id UUID)`: activas con `next_run_at <= p_now` |
| `lock_due_report_schedule(p_id UUID, p_now TIMESTAMPTZ)` | la fila, con la misma condición y `FOR UPDATE SKIP LOCKED` |
| `complete_report_schedule_run(p_id UUID, p_next_run_at TIMESTAMPTZ)` | `VOID`; borra el fallo |
| `fail_report_schedule_run(p_id UUID, p_failed_at TIMESTAMPTZ, p_error VARCHAR)` | `VOID`; solo si sigue activa y `next_run_at <= p_failed_at` |
| `get_active_administrator_emails()` | `TABLE (email VARCHAR(100))`: `role = 0 AND is_active` |

La tabla no tiene *trigger* de `updated_at`: todo `UPDATE` pone `updated_at = NOW()`.

- [ ] **Paso 1:** crear la rama `feature/scheduled-reports` desde `feature/dashboard`, con los cambios sin commit.
- [ ] **Paso 2:** agregar a la migración `ADD CONSTRAINT uq_report_schedules_type_cron UNIQUE (report_type, cron_expression)`.
- [ ] **Paso 3:** escribir las 10 funciones.
- [ ] **Paso 4:** aplicar con `bash Inventory.System.Database/tools/flyway.sh migrate --environment test` y luego `validate`. Esperado: ambos terminan sin errores. Las pruebas de las tareas 3 y 5 ejercitan las funciones.
- [ ] **Paso 5:** commit `feat(db): add run tracking to report schedules and their functions`.

### Task 2: Calendario de periodos

**Files:** crear `Domain/Enums/ReportFrequency.cs` (`Daily, Weekly, Monthly`), `Domain/Entities/ReportCalendar.cs` y `Tests/Unit/Reports/ReportCalendarTests.cs`.

**Produces:**

```csharp
public static class ReportCalendar
{
    // First period start strictly after the instant
    public static DateTimeOffset NextRun(ReportFrequency frequency, TimeZoneInfo zone, DateTimeOffset after);
    // From the first pending period to the last complete one; To is exclusive
    public static (DateTimeOffset From, DateTimeOffset To) PendingPeriod(ReportFrequency frequency, TimeZoneInfo zone, DateTimeOffset nextRunAt, DateTimeOffset now);
}
```

- [ ] **Paso 1:** escribir las pruebas. Con `America/Mexico_City` (UTC-6), salvo la última:

| Prueba | Entrada | Esperado (hora local) |
| --- | --- | --- |
| `NextRun_ReturnsTheNextPeriodStart` | martes 2026-12-08 10:00; `Daily`, `Weekly`, `Monthly` | 2026-12-09, 2026-12-14, 2027-01-01, a las 00:00 |
| `NextRun_AtAPeriodStart_ReturnsTheFollowingOne` | 2026-12-09 00:00, `Daily` | 2026-12-10 00:00 |
| `PendingPeriod_CoversThePreviousPeriod` | vence 2026-12-14, ahora 03:00 de ese día, `Weekly` | de 2026-12-07 a 2026-12-14 |
| `PendingPeriod_AfterMissedDays_CoversThemAll` | vence 2026-12-09, ahora 2026-12-12 03:00, `Daily` | de 2026-12-08 a 2026-12-12 |
| `PendingPeriod_Monthly_CrossesTheYear` | vence 2027-01-01, ahora 03:00 de ese día, `Monthly` | de 2026-12-01 a 2027-01-01 |
| `Daily_WhenMidnightIsSkippedOrRepeated_LeavesNoGaps` | `America/Havana`, 400 días seguidos desde 2026-01-01 | cada `NextRun` avanza entre 23 y 25 horas, y cada `To` es el `From` siguiente |

- [ ] **Paso 2:** `dotnet test --filter "FullyQualifiedName~ReportCalendarTests"`. Esperado: no compila, falta `ReportCalendar`.
- [ ] **Paso 3:** implementar. Se calcula con fechas locales y solo al final se convierte a instante: si la medianoche no existe, se usa la primera hora válida; si se repite, la primera de las dos (`GetAmbiguousTimeOffsets(...).Max()`). El resultado va en UTC, porque Npgsql lo exige.
- [ ] **Paso 4:** repetir el comando. Esperado: PASS.
- [ ] **Paso 5:** commit `feat(domain): add the report calendar`.

### Task 3: Administrar programaciones en la API

**Files:** crear el repositorio, `ReportScheduleService`, los errores, el controlador y los contratos; registrar en los dos `DependencyInjection.cs`; modificar `TestDatabase.CleanUpAsync` para borrar `report_schedules` antes que los usuarios. Pruebas en `Tests/Integration/Reports/ReportSchedulesTests.cs`.

**Consumes:** las funciones de la tarea 1 y `ReportCalendar.NextRun`.

**Produces:**

```csharp
public record ReportSchedule(Guid Id, int UserId, ReportFrequency Frequency, string TimeZone, bool IsActive,
    DateTimeOffset NextRunAt, DateTimeOffset? LastFailedAt, string? LastError);
public record SaveReportScheduleCommand(ReportFrequency Frequency, string TimeZone);
public enum SaveReportScheduleResult { Saved, NotFound, FrequencyConflict }

public interface IReportScheduleRepository
{
    Task<IReadOnlyList<ReportSchedule>> GetReportSchedulesAsync();
    Task<ReportSchedule?> GetReportScheduleByIdAsync(Guid id);
    // Null when the frequency already has a schedule
    Task<Guid?> CreateReportScheduleAsync(int userId, SaveReportScheduleCommand command, DateTimeOffset nextRunAt);
    Task<SaveReportScheduleResult> UpdateReportScheduleAsync(Guid id, SaveReportScheduleCommand command, DateTimeOffset nextRunAt);
    Task<bool> SetReportScheduleIsActiveAsync(Guid id, bool isActive, DateTimeOffset nextRunAt);
}

public interface IReportScheduleService
{
    Task<IReadOnlyList<ReportSchedule>> GetReportSchedulesAsync();
    Task<Result<Guid>> CreateReportScheduleAsync(SaveReportScheduleCommand command, int currentUserId);
    Task<Result> UpdateReportScheduleAsync(Guid id, SaveReportScheduleCommand command);
    Task<Result> SetReportScheduleIsActiveAsync(Guid id, bool isActive);
}
```

La conversión entre `ReportFrequency` y la expresión cron vive en el repositorio. La hora actual sale de `TimeProvider`.

| Ruta en `/api/report-schedules` | Respuesta |
| --- | --- |
| `GET` | `200` con un arreglo de `id, frequency, timeZone, isActive, nextRunAt, lastFailedAt, lastError` |
| `POST` `{frequency, timeZone}` | `201` con `{id}` |
| `PUT /{id:guid}` `{frequency, timeZone}` | `204` |
| `PATCH /{id:guid}/status` `{isActive}` | `204` |

Errores: `report_schedule.not_found` (`404`, "La programación no se encontró.") y `report_schedule.frequency_already_exists` (`409`, "Ya existe una programación con esa frecuencia."). La zona horaria se valida como en `GetDashboardQuery`.

- [ ] **Paso 1:** escribir las pruebas de integración. La clase borra todas las filas de `report_schedules` al empezar cada prueba, porque la frecuencia es única en toda la base:
  - `Create_ThenList_ReturnsItActiveWithAFutureRun`
  - `Save_WithAFrequencyInUse_Returns409`, al crear y al editar
  - `Create_WithInvalidData_Returns400`: frecuencia `"Hourly"`, numérica o ausente; zona vacía o `"Mars/Base"`
  - `Update_RecalculatesTheNextRun_AndClearsTheFailure`
  - `Update_AnInactiveSchedule_KeepsItInactive`
  - `Reactivate_StartsFromNow_AndClearsTheFailure`: con `next_run_at` vencida, pasa al futuro
  - `Activate_WhenAlreadyActive_KeepsThePendingRun`: con `next_run_at` vencida, no cambia
  - `UpdateAndStatus_OfAMissingSchedule_Return404`
  - `Endpoints_AsClerk_Return403` y `Endpoints_WithoutSession_Return401`
- [ ] **Paso 2:** `dotnet test --filter "FullyQualifiedName~ReportSchedulesTests"`. Esperado: FAIL con `404`.
- [ ] **Paso 3:** implementar. `SetReportScheduleIsActiveAsync` termina bien sin escribir si el estado ya es el pedido.
- [ ] **Paso 4:** repetir el comando. Esperado: PASS.
- [ ] **Paso 5:** commit `feat(api): manage report schedules`.

### Task 4: Generar y enviar los reportes vencidos

**Files:** crear `ReportRunService`, `BrevoReportEmailSender` y `BrevoOptions`; ampliar el repositorio; modificar `IInventoryService`, `InventoryService`, `InventoryController`, `InventoryServiceTests` y `appsettings.json.example`. Pruebas en `Tests/Unit/Reports/ReportRunServiceTests.cs` y `BrevoReportEmailSenderTests.cs`, con `FakeReportScheduleRepository` y `FakeReportEmailSender` en `Unit/Fakes`.

**Consumes:** `ReportSchedule`, `IReportScheduleRepository` y `ReportCalendar`.

**Produces:**

```csharp
// ExportStockMovementsAsync now returns Result<StockMovementReport>: the email needs to know if it is empty
public record StockMovementReport(byte[] Content, int RowCount);

public record ReportEmail(IReadOnlyList<string> Recipients, string Subject, string Body, string FileName, byte[] Content);
public interface IReportEmailSender { Task SendAsync(ReportEmail email); }   // throws ReportEmailException
public class ReportEmailException(string message) : Exception(message);     // message is safe to store

public record ReportRunSummary(int Sent, int Failed);
public interface IReportRunService { Task<ReportRunSummary> RunDueReportsAsync(); }

// Added to IReportScheduleRepository
Task<IReadOnlyList<Guid>> GetDueReportScheduleIdsAsync(DateTimeOffset now);
Task<ReportSchedule?> LockDueReportScheduleAsync(Guid id, DateTimeOffset now);   // null: taken, done or no longer due
Task CompleteReportScheduleRunAsync(Guid id, DateTimeOffset nextRunAt);
Task FailReportScheduleRunAsync(Guid id, DateTimeOffset failedAt, string error);
Task<IReadOnlyList<string>> GetActiveAdministratorEmailsAsync();
```

Algoritmo por cada programación vencida: hasta dos intentos, **cada uno en su propia transacción**, porque un error de SQL invalida la anterior. Dentro: bloquear la fila, calcular el periodo, exportar, enviar y completar. Si el bloqueo devuelve `null`, se salta sin contarla. Tras el segundo fallo se llama a `FailReportScheduleRunAsync` fuera de la transacción, y se sigue con la siguiente.

Textos fijos:

| Caso | Texto |
| --- | --- |
| Asunto | `Reporte de movimientos: 07/12/2026 a 13/12/2026`; con un solo día, `Reporte de movimientos: 08/12/2026` |
| Cuerpo con movimientos | `Se adjunta el reporte con 42 movimientos.` (`1 movimiento`) |
| Cuerpo sin movimientos | `No hubo movimientos en este periodo.` |
| Archivo | `movimientos-2026-12-07-a-2026-12-13.xlsx`; con un solo día, `movimientos-2026-12-08.xlsx` |
| Sin administradores | `No hay administradores activos para recibir el reporte.` |
| Brevo sin configurar | `El envío de correo no está configurado.` |
| Brevo falla o no responde | `No se pudo enviar el correo.` |
| Exportación rechazada | el `Message` del `Error` |
| Cualquier otra excepción | `No se pudo generar el reporte.` |

- [ ] **Paso 1:** escribir las pruebas de `ReportRunService`:
  - `Run_WithNothingDue_SendsNothing`: `(0, 0)`
  - `Run_SendsThePeriodToTheAdministrators_AndMovesTheNextRun`: asunto, archivo, destinatarios y próxima fecha
  - `Run_WithoutMovements_SendsTheEmailAndSaysSo`
  - `Run_WhenTheFirstAttemptFails_SendsOnTheSecond`: `(1, 0)`, 2 transacciones y ningún fallo guardado
  - `Run_WhenBothAttemptsFail_SavesTheFailure_AndKeepsTheNextRun`: `(0, 1)`
  - `Run_WhenOneFails_StillSendsTheOthers`: `(1, 1)`
  - `Run_WhenTheScheduleIsTaken_SkipsIt`: `(0, 0)`
  - `Run_WithoutActiveAdministrators_SavesTheFailure`
  - `Run_WhenTheReportIsTooLarge_SavesThatError`
- [ ] **Paso 2:** escribir las pruebas de `BrevoReportEmailSender` con un `HttpMessageHandler` falso, como `WebPushNotifierTests`:
  - `Send_PostsTheEmailWithItsAttachment`: `POST https://api.brevo.com/v3/smtp/email`, cabecera `api-key` y JSON con `sender`, `to`, `subject`, `textContent` y `attachment[0].name/content` en base64
  - `Send_WhenBrevoRejectsItOrTimesOut_ThrowsASafeMessage`: `400`, `500` y `TaskCanceledException`
  - `Send_WithoutConfiguration_ThrowsAndCallsNothing`
- [ ] **Paso 3:** `dotnet test --filter "FullyQualifiedName~Unit.Reports"`. Esperado: no compila.
- [ ] **Paso 4:** implementar. `BrevoOptions` (sección `Brevo`: `ApiKey`, `SenderEmail`, `SenderName`) se valida como `PushOptions`: todo o nada. El `HttpClient` usa 25 segundos de espera. En el log solo va el código de estado, no la respuesta de Brevo.
- [ ] **Paso 5:** `dotnet test --filter "FullyQualifiedName~Tests.Unit"`. Esperado: PASS, incluidas las pruebas de inventario.
- [ ] **Paso 6:** commit `feat(api): build and email the due reports`.

### Task 5: Endpoint de ejecución

**Files:** modificar `ReportSchedulesController`, `RateLimitingExtensions`, `Program.cs`, `appsettings.json.example`, `ApiFactory` e `IntegrationTest`; crear `Api/Options/ReportRunOptions.cs`. Pruebas en `ReportSchedulesTests.cs`.

**Consumes:** `IReportRunService.RunDueReportsAsync()` y `FakeReportEmailSender`.

**Produces:** `POST /api/report-schedules/run` con `X-Report-Key`. Responde `200` o, si falló algún reporte, `500`; en ambos casos con `{sent, failed}`. Sin la clave correcta, `401`. Configuración: `Reports:RunKey`, vacía o de al menos 32 caracteres; vacía rechaza todas las llamadas.

`ApiFactory` reemplaza siempre `IReportEmailSender` por `FakeReportEmailSender`, para no enviar correos reales, y define una clave de prueba. `IntegrationTest` expone `protected FakeReportEmailSender Emails`.

- [ ] **Paso 1:** escribir las pruebas. Vencen la programación con `UPDATE report_schedules SET next_run_at = …`. Otras pruebas crean usuarios y movimientos a la vez, así que se comprueban solo los propios:
  - `Run_SendsTheReportToActiveAdministratorsOnly`: no a encargados ni a inactivos
  - `Run_IncludesOnlyTheMovementsOfTheLocalPeriod`: un movimiento en el inicio exacto, uno un segundo antes y otro en el final exacto; se lee el Excel con ClosedXML
  - `Run_Twice_SendsOnce`
  - `Run_AtTheSameTime_SendsOnce`: dos llamadas con `Task.WhenAll`
  - `Run_SkipsInactiveSchedules`
  - `Run_WhenTheEmailFails_Returns500_SavesTheFailure_AndSendsItNextTime`
  - `Fail_AfterTheScheduleWasEdited_ChangesNothing`: llama a la función SQL con `next_run_at` en el futuro
  - `Run_WhenTheCallerDisconnects_StillFinishes`: se cancela la petición durante un envío retenido; después la programación queda completada, con un solo correo
  - `Run_WithAMissingOrWrongKey_Returns401_AndSendsNothing`, también con sesión de administrador
- [ ] **Paso 2:** `dotnet test --filter "FullyQualifiedName~ReportSchedulesTests"`. Esperado: FAIL.
- [ ] **Paso 3:** implementar con `[AllowAnonymous]` y `[EnableRateLimiting("report-run")]`, 10 por minuto por IP. La clave se compara con `CryptographicOperations.FixedTimeEquals` sobre los SHA-256. La acción no recibe `CancellationToken`.
- [ ] **Paso 4:** ejecutar todo `dotnet test`. Esperado: PASS.
- [ ] **Paso 5:** commit `feat(api): run the due reports with a shared key`.

### Task 6: Pantalla "Configuración de reportes"

**Files:** crear `features/reports/reportSchedulesApi.ts`, `features/reports/list/{ReportSchedulesPage.tsx,ReportScheduleCard.tsx,config.tsx}`, `features/reports/form/{ReportScheduleFormModal.tsx,config.ts}`, `features/reports/nextRun.ts`, `shared/types/report.types.ts` y `tests/reportSchedules.test.mjs`; modificar `InventoryApp.tsx`.

**Consumes:** las rutas de la tarea 3.

**Produces:** `getReportSchedules(filters, signal)`, `createReportSchedule(frequency)`, `updateReportSchedule(id, frequency)`, `setReportScheduleStatus(id, isActive)` y `nextRunText(schedule): string`. Las dos de guardar agregan la zona horaria del navegador. `getReportSchedules` envuelve el arreglo en un `PaginationResult` de una sola página, para reutilizar `usePaginatedList` y `AppRecordViewer`. `nextRunText` va en un `.ts` aparte porque las pruebas de Node no leen `.tsx`.

- [ ] **Paso 1:** escribir las pruebas, con el ayudante `answer` de `usersApi.test.mjs`:
  - `the list is returned as a single page`
  - `create and update send the frequency and the browser time zone`
  - `status sends only isActive`
  - `a frequency in use keeps the API code so the form can mark the field`
  - `the next run shows the local day of the schedule, and a dash when it is inactive`: `2026-12-09T06:00:00Z` en `America/Mexico_City` da `09/12/2026`
- [ ] **Paso 2:** `pnpm test`. Esperado: FAIL, falta el módulo.
- [ ] **Paso 3:** implementar siguiendo `features/users`:
  - Columnas: Reporte ("Movimientos"), Frecuencia ("Diaria", "Semanal", "Mensual"), Próxima ejecución, Estado y Último fallo (fecha y mensaje, o "—").
  - Acciones: Editar y Activar o Desactivar, con confirmación al desactivar. Sin búsqueda ni filtros.
  - Formulario: un `Select` de frecuencia, con un texto que explica cuándo llega y qué cubre.
  - Menú: `{ key: "reportes", label: "Configuración de reportes", icon: <MailOutlined /> }`, al final y en `adminOnly`.
- [ ] **Paso 4:** `pnpm lint`, `pnpm test` y `pnpm build`. Esperado: sin errores.
- [ ] **Paso 5:** con la API y la base locales, crear, editar y desactivar una programación en tamaño de escritorio y de celular. Comprobar que un encargado no ve la entrada.
- [ ] **Paso 6:** commit `feat(frontend): add the report settings page`.

### Task 7: Workflow y documentación

**Files:** crear `.github/workflows/scheduled-reports.yml` y `docs/adr/ADR-027-reportes-programados-con-github-actions-y-brevo.md`; modificar `docs/adr.md`, `docs/project-documentation.md` (RF-021, modelo de datos y sección 16), `docs/IMPLEMENTATION_PLAN.md`, `docs/CURRENT_TASK.md` y `docs/testing/*.md`.

- [ ] **Paso 1:** escribir el workflow:
  - `schedule` con `0 9 * * *` y `workflow_dispatch`; `permissions: {}`; `timeout-minutes: 15`.
  - La URL sale de `vars.REPORTS_API_URL` y la clave de `secrets.REPORTS_RUN_KEY`, ambas como variables de entorno.
  - Hasta 3 intentos de `curl --max-time 180`, con 30 segundos entre ellos. Solo repite con los códigos `000`, `502`, `503` y `504`. `200` termina bien; cualquier otro, con error. No usar `--retry`, porque también repite los `500`, que la API ya reintentó.
- [ ] **Paso 2:** probar el script con la API local: con la clave correcta termina en 0; con una incorrecta termina en 1 sin repetir; con la API apagada hace 3 intentos y termina en 1.
- [ ] **Paso 3:** escribir el ADR-027 con los enfoques A, B y C de la spec y las variables de Render: `Brevo__ApiKey`, `Brevo__SenderEmail`, `Brevo__SenderName` y `Reports__RunKey`. Actualizar los demás documentos y los conteos de pruebas con los resultados reales.
- [ ] **Paso 4:** `dotnet test`, `pnpm lint`, `pnpm test` y `pnpm build`. Esperado: sin errores.
- [ ] **Paso 5:** commit `feat(ci): trigger the scheduled reports every day` y commit `docs: record the scheduled reports`.

## Pendiente fuera del plan

El correo real se comprueba con `workflow_dispatch`, cuando el dueño del repositorio haya configurado Brevo y los secretos de Render y GitHub, y el workflow esté en la rama por defecto.

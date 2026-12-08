using Inventory.System.Application.Common.Results;

namespace Inventory.System.Application.Common.Errors;

public static class ReportScheduleErrors
{
    public static readonly Error NotFound =
        new("report_schedule.not_found", "La programación no se encontró.", ErrorType.NotFound);

    public static readonly Error FrequencyAlreadyExists =
        new("report_schedule.frequency_already_exists", "Ya existe una programación con esa frecuencia.", ErrorType.Conflict);
}

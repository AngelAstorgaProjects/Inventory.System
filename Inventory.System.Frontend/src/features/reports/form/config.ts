import type { ReportFrequency } from "../../../shared/types/report.types";

export const frequencyAlreadyExistsCode = "report_schedule.frequency_already_exists";

export const frequencyNotes: Record<ReportFrequency, string> = {
  Daily: "Llega cada madrugada con los movimientos del día anterior.",
  Weekly: "Llega el lunes de madrugada con los movimientos de la semana anterior, de lunes a domingo.",
  Monthly: "Llega el día 1 de madrugada con los movimientos del mes anterior.",
};

export const reportScheduleFormText = {
  createTitle: "Programar reporte",
  editTitle: "Editar programación",
  createButton: "Programar reporte",
  editButton: "Guardar cambios",
  created: "Reporte programado.",
  updated: "Programación actualizada.",
  recipientsNote: "El reporte de movimientos se envía por correo a todos los administradores activos.",
};

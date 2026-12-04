// Turns a getUserMedia failure into a message the user can act on.
export function cameraErrorText(error: unknown, isSecureContext: boolean) {
  if (!isSecureContext) return "La cámara solo funciona si la página se abre con https.";
  const name = error instanceof Error ? error.name : "";
  if (name === "NotAllowedError" || name === "SecurityError") {
    return "No hay permiso para usar la cámara. Actívalo en la configuración del navegador y vuelve a intentarlo.";
  }
  if (name === "NotFoundError" || name === "OverconstrainedError") return "No se encontró una cámara en este dispositivo.";
  if (name === "NotReadableError") return "La cámara está en uso por otra aplicación. Ciérrala y vuelve a intentarlo.";
  return "No se pudo abrir la cámara. Escribe el código a mano.";
}

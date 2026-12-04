import { apiFetch } from "../../shared/api/apiFetch.ts";
import { setAccessToken } from "../../shared/api/session.ts";
import type { AuthResponse, LoginRequest } from "../../shared/types/auth.types";

const loginFailed = "No se pudo iniciar sesión. Inténtalo de nuevo.";
const loginMessages: Record<number, string> = {
  401: "Usuario o contraseña incorrectos.",
  429: "Demasiados intentos. Espera un minuto e inténtalo de nuevo.",
};

export async function login(credentials: LoginRequest) {
  const response = await apiFetch("/api/auth/login", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(credentials),
  }).catch(() => {
    throw new Error(loginFailed);
  });
  if (!response.ok) {
    throw new Error(loginMessages[response.status] ?? loginFailed);
  }
  const session = (await response.json()) as AuthResponse;
  setAccessToken(session.accessToken);
  return session;
}

export async function logout() {
  const response = await apiFetch("/api/auth/logout", { method: "POST" });
  // The cookie survives a failed logout, so a reload would sign the user back in.
  if (!response.ok) throw new Error("No se pudo cerrar la sesión.");
  setAccessToken(null);
}

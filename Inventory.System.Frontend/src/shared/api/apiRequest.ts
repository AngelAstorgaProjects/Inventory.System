import { apiFetch } from "./apiFetch.ts";

// Messages for answers that carry no business message of their own.
const statusMessages: Record<number, string> = {
  0: "No se pudo conectar con el servidor. Revisa tu conexión.",
  400: "Revisa los datos e inténtalo de nuevo.",
  401: "Tu sesión terminó. Vuelve a iniciar sesión.",
  403: "No tienes permiso para realizar esta acción.",
  404: "No se encontró lo que buscabas.",
  429: "Demasiadas solicitudes. Espera un momento e inténtalo de nuevo.",
};
const unexpected = "Ocurrió un error inesperado. Inténtalo de nuevo.";

// status 0 means the request never got an answer. code is the business code from the API (e.g. "product.not_found").
export class ApiError extends Error {
  status: number;
  code?: string;

  constructor(message: string, status: number, code?: string) {
    super(message);
    this.name = "ApiError";
    this.status = status;
    this.code = code;
  }
}

type ProblemDetails = { title?: string; code?: string };

async function toApiError(response: Response) {
  const problem = (await response.json().catch(() => ({}))) as ProblemDetails;
  const message = problem.code || response.status >= 500
    ? (problem.title ?? unexpected)
    : (statusMessages[response.status] ?? unexpected);
  return new ApiError(message, response.status, problem.code);
}

// apiFetch plus error handling: resolves to a successful response or rejects with an ApiError.
async function sendRequest(path: string, init: RequestInit) {
  const response = await apiFetch(path, init).catch((error: unknown) => {
    // A cancelled request is not a connection problem: let the caller ignore it.
    if (init.signal?.aborted) throw error;
    throw new ApiError(statusMessages[0], 0);
  });
  if (!response.ok) throw await toApiError(response);
  return response;
}

// Resolves to the JSON body (undefined for 204).
export async function apiRequest<T>(path: string, init: RequestInit = {}): Promise<T> {
  const response = await sendRequest(path, init);
  return (response.status === 204 ? undefined : await response.json()) as T;
}

// Resolves to the content of a file.
export async function apiDownload(path: string) {
  return (await sendRequest(path, {})).blob();
}

// Resolves to the content as it arrives, for an answer that stays open.
export async function apiStream(path: string, signal: AbortSignal) {
  return (await sendRequest(path, { signal })).body!;
}

export function jsonBody(method: string, body: unknown): RequestInit {
  return { method, headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) };
}

export function toQueryString(params: Record<string, string | number | boolean | null | undefined>) {
  const entries = Object.entries(params)
    .filter(([, value]) => value !== null && value !== undefined && value !== "")
    .map(([key, value]) => [key, String(value)]);
  return entries.length ? `?${new URLSearchParams(entries)}` : "";
}

import { ApiError } from "../../shared/api/apiRequest.ts";
import type { RememberedUser } from "./offlineDb.ts";

// Same as the session of the API: nobody works longer without the server than with it
const offlineLimitMs = 12 * 60 * 60 * 1000;

// The server may have done the work: only send again what is safe to repeat.
// An error without status never got a whole answer.
export function unreachable(error: unknown) {
  const status = (error as { status?: number } | null)?.status;
  return status === undefined || [0, 502, 503, 504].includes(status);
}

// Stops waiting, but does not cancel the request: the server may still complete it
export function withTimeout<T>(work: Promise<T>, ms: number): Promise<T> {
  let timer: ReturnType<typeof setTimeout>;
  const timeout = new Promise<never>((_, reject) => {
    timer = setTimeout(() => reject(new ApiError("El servidor tarda demasiado en responder.", 0)), ms);
  });
  return Promise.race([work, timeout]).finally(() => clearTimeout(timer));
}

export function canUseOffline(remembered: RememberedUser | undefined, now: number): remembered is RememberedUser {
  if (!remembered) return false;
  const elapsed = now - remembered.lastContactAt;
  return elapsed >= 0 && elapsed <= offlineLimitMs;
}

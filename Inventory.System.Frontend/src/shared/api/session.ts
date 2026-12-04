import type { AuthResponse } from "../types/auth.types";

const retryDelayMs = 500;

let accessToken: string | null = null;
let pendingRefresh: Promise<AuthResponse | null> | null = null;
let onSessionLost = () => {};

export function getAccessToken() {
  return accessToken;
}

export function setAccessToken(token: string | null) {
  accessToken = token;
}

export function setSessionLostHandler(handler: () => void) {
  onSessionLost = handler;
}

function requestRefresh() {
  return fetch("/api/auth/refresh", {
    method: "POST",
    headers: { "X-CSRF-Protection": "1" },
  });
}

async function renewSession(): Promise<AuthResponse | null> {
  let response = await requestRefresh();
  if (response.status === 401) {
    // Another tab may have just rotated the cookie.
    await new Promise((resolve) => setTimeout(resolve, retryDelayMs));
    response = await requestRefresh();
  }
  if (response.status === 401) {
    accessToken = null;
    onSessionLost();
    return null;
  }
  if (!response.ok) {
    // 429 or server error: the session may still be valid.
    throw Object.assign(new Error("No se pudo renovar la sesión."), {
      status: response.status,
    });
  }
  const session = (await response.json()) as AuthResponse;
  accessToken = session.accessToken;
  return session;
}

// Resolves to null when there is no valid session. Concurrent calls share one request.
export function refresh() {
  pendingRefresh ??= renewSession().finally(() => {
    pendingRefresh = null;
  });
  return pendingRefresh;
}

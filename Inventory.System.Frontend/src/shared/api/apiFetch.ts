import { getAccessToken, refresh } from "./session.ts";

export async function apiFetch(path: string, init: RequestInit = {}) {
  const send = (token: string | null) => {
    const headers = new Headers(init.headers);
    if (token) headers.set("Authorization", `Bearer ${token}`);
    return fetch(path, { ...init, headers });
  };

  const sentToken = getAccessToken();
  const response = await send(sentToken);
  if (response.status !== 401 || path === "/api/auth/login") return response;

  // A late 401 may arrive after another request already renewed the token.
  if (getAccessToken() === sentToken) {
    const session = await refresh();
    // The session is no longer valid: hand back the original 401.
    if (!session) return response;
  }
  return send(getAccessToken());
}

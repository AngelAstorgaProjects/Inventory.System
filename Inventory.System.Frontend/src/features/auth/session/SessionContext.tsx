import { useEffect, useState } from "react";
import type { ReactNode } from "react";
import {
  refresh,
  setAccessToken,
  setSessionLostHandler,
} from "../../../shared/api/session.ts";
import type {
  AuthResponse,
  LoginRequest,
} from "../../../shared/types/auth.types";
import type { User } from "../../../shared/types/user.types";
import * as authApi from "../authApi.ts";
import { SessionContext } from "./useSession.ts";

function toUser({ userId, name, lastName, role }: AuthResponse): User {
  return { id: userId, name, lastName, role };
}

// Tells the other tabs about a logout; a channel never receives its own messages.
const logoutChannel = new BroadcastChannel("logout");

export function SessionProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    setSessionLostHandler(() => setUser(null));
    logoutChannel.onmessage = () => {
      setAccessToken(null);
      setUser(null);
    };
    refresh()
      .then((response) => setUser(response && toUser(response)))
      // 429, server error or no connection: show the login; the cookie is kept for the next load.
      .catch(() => {})
      .finally(() => setLoading(false));

    // The back button can restore an old page, still signed in, after a logout: reload to ask the API again.
    const onPageShow = (event: PageTransitionEvent) => {
      if (event.persisted) location.reload();
    };
    window.addEventListener("pageshow", onPageShow);
    return () => window.removeEventListener("pageshow", onPageShow);
  }, []);

  async function login(credentials: LoginRequest) {
    setUser(toUser(await authApi.login(credentials)));
  }

  async function logout() {
    await authApi.logout();
    logoutChannel.postMessage(null);
    setUser(null);
  }

  return (
    <SessionContext value={{ user, loading, login, logout }}>
      {children}
    </SessionContext>
  );
}

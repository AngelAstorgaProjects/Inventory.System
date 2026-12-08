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
import { canUseOffline, unreachable } from "../../offline/connection.ts";
import { offlineDb } from "../../offline/offlineDb.ts";
import { reportUnreachable } from "../../offline/offlineStore.ts";
import * as authApi from "../authApi.ts";
import { SessionContext } from "./useSession.ts";

function toUser({ userId, name, lastName, role }: AuthResponse): User {
  return { id: userId, name, lastName, role };
}

// How long to wait for the first answer before working with the remembered user
const offlineAfterMs = 10_000;

// To open the app without a connection. Never the token: the API asks for the session again as soon as it answers.
// A browser that cannot save it only loses the offline use.
const rememberUser = (user: User | null) =>
  offlineDb.setUser(user && { user, lastContactAt: Date.now() }).catch(() => undefined);

// Tells the other tabs about a logout; a channel never receives its own messages.
const logoutChannel = new BroadcastChannel("logout");

export function SessionProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    setSessionLostHandler(() => {
      setUser(null);
      void rememberUser(null);
    });
    logoutChannel.onmessage = () => {
      setAccessToken(null);
      setUser(null);
    };
    let answered = false;
    const enterOffline = async () => {
      const remembered = await offlineDb.getUser().catch(() => undefined);
      // The server may have answered meanwhile, even that the session is over
      if (answered || !canUseOffline(remembered, Date.now())) return false;
      // So the first screen does not wait for the server again
      reportUnreachable();
      setUser((current) => current ?? remembered.user);
      return true;
    };
    // Only stops waiting. The request goes on: the server may have rotated the cookie, and cancelling would lose the new one.
    const slow = setTimeout(async () => {
      if (await enterOffline()) setLoading(false);
    }, offlineAfterMs);
    refresh()
      .then((response) => {
        answered = true;
        const signedIn = response && toUser(response);
        setUser(signedIn);
        if (signedIn) void rememberUser(signedIn);
      })
      // No connection: go on with the remembered user. 429 or server error: show the login; the cookie is kept for the next load.
      .catch(async (error: unknown) => {
        if (unreachable(error)) await enterOffline();
      })
      .finally(() => {
        clearTimeout(slow);
        setLoading(false);
      });

    // The back button can restore an old page, still signed in, after a logout: reload to ask the API again.
    const onPageShow = (event: PageTransitionEvent) => {
      if (event.persisted) location.reload();
    };
    window.addEventListener("pageshow", onPageShow);
    return () => {
      clearTimeout(slow);
      window.removeEventListener("pageshow", onPageShow);
    };
  }, []);

  async function login(credentials: LoginRequest) {
    const signedIn = toUser(await authApi.login(credentials));
    setUser(signedIn);
    void rememberUser(signedIn);
  }

  async function logout() {
    await authApi.logout();
    await rememberUser(null);
    logoutChannel.postMessage(null);
    setUser(null);
  }

  return (
    <SessionContext value={{ user, loading, login, logout }}>
      {children}
    </SessionContext>
  );
}

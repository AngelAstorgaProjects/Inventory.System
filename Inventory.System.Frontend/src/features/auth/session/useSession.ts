import { createContext, useContext } from "react";
import type { LoginRequest } from "../../../shared/types/auth.types";
import type { User } from "../../../shared/types/user.types";

export type SessionValue = {
  user: User | null;
  /** True until the first refresh answers; do not redirect or sign in before that. */
  loading: boolean;
  login: (credentials: LoginRequest) => Promise<void>;
  logout: () => Promise<void>;
};

export const SessionContext = createContext<SessionValue | null>(null);

export function useSession() {
  const session = useContext(SessionContext);
  if (!session) throw new Error("useSession requires SessionProvider.");
  return session;
}


import { createContext, useContext } from "react";
import type { LoginRequest } from "../../../shared/types/auth.types";
import { UserRole, type User } from "../../../shared/types/user.types";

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

// Only hides actions; the API is what enforces the role (403).
export function useIsAdmin() {
  return useSession().user?.role === UserRole.Administrator;
}


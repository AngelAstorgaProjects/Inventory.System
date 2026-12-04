import type { UserRole } from "../types/user.types";

// Keys are the UserRole values; plain strings so the node test runner can load this file.
export const USER_ROLE_LABELS: Record<UserRole, string> = {
  Administrator: "Administrador",
  Clerk: "Encargado",
} as Record<UserRole, string>;

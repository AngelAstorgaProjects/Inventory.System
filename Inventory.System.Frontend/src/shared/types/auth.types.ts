import type { UserRole } from "./user.types";

export type LoginRequest = {
  username: string;
  password: string;
};

export type AuthResponse = {
  accessToken: string;
  userId: number;
  name: string;
  lastName: string;
  role: UserRole;
};

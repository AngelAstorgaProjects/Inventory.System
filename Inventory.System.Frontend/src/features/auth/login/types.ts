import type { LoginRequest } from "../../../shared/types/auth.types";

export type LoginFormProps = {
  onSubmit: (values: LoginRequest) => void;
  loading?: boolean;
  error?: string;
};
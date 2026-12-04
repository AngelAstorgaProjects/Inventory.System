import { Alert, Button, Form, Input } from "antd";
import type { LoginRequest } from "../../../shared/types/auth.types";
import type { LoginFormProps } from "./types";


export function LoginForm({
  onSubmit,
  loading = false,
  error,
}: LoginFormProps) {
  return (
    <Form<LoginRequest>
      layout="vertical"
      onFinish={onSubmit}
    >
      {error && (
        <Form.Item>
          <Alert type="error" title={error} showIcon />
        </Form.Item>
      )}
      <Form.Item
        label="Usuario"
        name="username"
        rules={[
          { required: true, whitespace: true, message: "Escribe tu usuario." },
          { max: 50, message: "El usuario admite máximo 50 caracteres." },
        ]}
      >
        <Input autoComplete="username" autoFocus />
      </Form.Item>
      <Form.Item
        label="Contraseña"
        name="password"
        rules={[
          { required: true, message: "Escribe tu contraseña." },
          { max: 128, message: "La contraseña admite máximo 128 caracteres." },
        ]}
      >
        <Input.Password autoComplete="current-password" />
      </Form.Item>
      <Button block type="primary" htmlType="submit" loading={loading}>
        Iniciar sesión
      </Button>
    </Form>
  );
}

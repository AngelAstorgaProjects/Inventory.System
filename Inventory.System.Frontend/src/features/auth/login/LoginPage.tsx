import { BarcodeOutlined } from "@ant-design/icons";
import { Modal } from "antd";
import { useState } from "react";
import { Navigate } from "react-router";
import { Subtitle, Title } from "../../../shared/ui";
import type { LoginRequest } from "../../../shared/types/auth.types";
import { useSession } from "../session/useSession";
import { LoginForm } from "./LoginForm";

export function LoginPage() {
  const { user, loading, login } = useSession();
  const [sending, setSending] = useState(false);
  const [error, setError] = useState("");

  async function signIn(credentials: LoginRequest) {
    setSending(true);
    setError("");
    try {
      await login(credentials);
    } catch (failure) {
      setError((failure as Error).message);
    } finally {
      setSending(false);
    }
  }

  if (user) return <Navigate to="/" replace />;

  return (
    <main className="login-page">
      <div className="brand">
        <span className="brand-icon">
          <BarcodeOutlined />
        </span>
        <span>
          Easy<span className="brand-light">Sell</span>
        </span>
      </div>
      <Modal
        open
        centered
        width={440}
        className="login-modal"
        title={<Title>Inicia sesión</Title>}
        closable={false}
        keyboard={false}
        mask={false}
        footer={null}
      >
        <Subtitle>Entra con tu usuario y contraseña.</Subtitle>
        <LoginForm
          loading={loading || sending}
          error={error}
          onSubmit={signIn}
        />
      </Modal>
    </main>
  );
}

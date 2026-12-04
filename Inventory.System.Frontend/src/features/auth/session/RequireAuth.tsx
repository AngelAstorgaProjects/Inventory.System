import { Spin } from "antd";
import { Navigate, Outlet } from "react-router";
import { useSession } from "./useSession";

export function RequireAuth() {
  const { user, loading } = useSession();
  if (loading) return <Spin fullscreen />;
  return user ? <Outlet /> : <Navigate to="/login" replace />;
}

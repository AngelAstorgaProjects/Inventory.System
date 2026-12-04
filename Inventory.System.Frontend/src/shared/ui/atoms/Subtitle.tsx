import type { ReactNode } from "react";

export function Subtitle({ children }: { children: ReactNode }) {
  return <p className="app-subtitle">{children}</p>;
}

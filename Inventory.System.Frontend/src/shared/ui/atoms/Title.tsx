import type { ReactNode } from "react";

export function Title({ children }: { children: ReactNode }) {
  return <h1 className="app-title">{children}</h1>;
}

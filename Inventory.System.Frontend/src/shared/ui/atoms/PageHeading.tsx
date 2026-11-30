import type { ReactNode } from "react";

export function PageHeading({
  title,
  subtitle,
  extra,
}: {
  title: string;
  subtitle?: string;
  extra?: ReactNode;
}) {
  return (
    <div className="page-heading">
      <div>
        <h1>
          {title}
          <span className="heading-dot">.</span>
        </h1>
        {subtitle && <p>{subtitle}</p>}
      </div>
      {extra}
    </div>
  );
}

import type { ReactNode } from "react";
import { Subtitle } from "./Subtitle";
import { Title } from "./Title";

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
        <Title>
          {title}
          <span className="heading-dot">.</span>
        </Title>
        {subtitle && <Subtitle>{subtitle}</Subtitle>}
      </div>
      {extra}
    </div>
  );
}

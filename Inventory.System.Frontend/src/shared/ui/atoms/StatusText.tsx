import { ACTIVE_STATUS_LABELS } from "../../constants/status.labels";

export function IsActiveStatusText({ active }: { active: boolean }) {
  return (
    <span className={`product-status ${active ? "active" : "inactive"}`}>
      {active ? ACTIVE_STATUS_LABELS.ACTIVE : ACTIVE_STATUS_LABELS.INACTIVE}
    </span>
  );
}

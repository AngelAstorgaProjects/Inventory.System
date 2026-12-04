import { USER_ROLE_LABELS } from "../../constants/role.labels";
import { UserRole } from "../../types/user.types";
import { AppSelect } from "./AppSelect";

type RoleKey = "all" | UserRole;

// "all" maps to null, the value the API expects for role when it should not filter.
const options: { label: string; value: RoleKey }[] = [
  { label: "Todos los roles", value: "all" },
  ...Object.values(UserRole).map((role) => ({ label: USER_ROLE_LABELS[role], value: role })),
];

export function UserRoleFilter({ value, onChange }: { value: UserRole | null; onChange: (value: UserRole | null) => void }) {
  return (
    <AppSelect<RoleKey>
      ariaLabel="Filtrar por rol"
      options={options}
      value={value ?? "all"}
      onChange={(selected) => onChange(selected === "all" ? null : selected)}
    />
  );
}

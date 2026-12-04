import { useEffect, useState } from "react";
import type { UserListItem } from "../../../shared/types/user.types";
import { AppSelect } from "../../../shared/ui/molecules/AppSelect";
import { getUsers } from "../../users/usersApi";

// "all" maps to null, the value the API expects for userId when it should not filter.
export function SellerFilter({ value, onChange }: { value: number | null; onChange: (userId: number | null) => void }) {
  const [users, setUsers] = useState<UserListItem[]>([]);
  const [error, setError] = useState(false);

  useEffect(() => {
    // shortcut: only the first 100 users, enough for one store; search in the API if there are ever more
    getUsers({ page: 1, pageSize: 100, role: null, isActive: null }).then(
      (page) => setUsers(page.items),
      () => setError(true),
    );
  }, []);

  return (
    <AppSelect<number | "all">
      ariaLabel="Filtrar por usuario"
      error={error}
      errorMessage="No se pudieron cargar los usuarios."
      options={[
        { label: "Todos los usuarios", value: "all" },
        ...users.map((user) => ({ label: `${user.name} ${user.lastName}`, value: user.id })),
      ]}
      value={value ?? "all"}
      onChange={(selected) => onChange(selected === "all" ? null : selected)}
    />
  );
}

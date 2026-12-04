import { dateTime } from "../../../shared/format";
import { USER_ROLE_LABELS } from "../../../shared/constants/role.labels";
import type { UserDetail } from "../../../shared/types/user.types";
import { IsActiveStatusText } from "../../../shared/ui/atoms/StatusText";
import { AppDetailModal } from "../../../shared/ui/organisms/AppDetailModal";
import { getUser } from "../usersApi";

const userDetailItems = (user: UserDetail) => [
  { key: "name", label: "Nombre", children: `${user.name} ${user.lastName}` },
  { key: "username", label: "Usuario", children: user.username },
  { key: "email", label: "Correo electrónico", children: user.email },
  { key: "role", label: "Rol", children: USER_ROLE_LABELS[user.role] },
  { key: "status", label: "Estado", children: <IsActiveStatusText active={user.isActive} /> },
  { key: "created", label: "Registrado", children: dateTime(user.createdAt) },
  { key: "updated", label: "Última modificación", children: dateTime(user.updatedAt) },
];

export function UserDetailModal({ userId, onClose }: { userId: number; onClose: () => void }) {
  return (
    <AppDetailModal
      title="Detalle del usuario"
      id={userId}
      load={getUser}
      items={userDetailItems}
      onClose={onClose}
    />
  );
}

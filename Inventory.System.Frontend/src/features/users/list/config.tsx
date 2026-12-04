import type { TableColumnsType } from "antd";
import { USER_ROLE_LABELS } from "../../../shared/constants/role.labels";
import { IsActiveStatusText } from "../../../shared/ui/atoms/StatusText";
import type { RowAction } from "../../../shared/ui/molecules/RowActionsMenu";
import {
  UserOrderBy,
  type UserFilters,
  type UserListItem,
  type UserRole,
} from "../../../shared/types/user.types";

export const usersList = {
  title: "Usuarios",
  searchPlaceholder: "Buscar por usuario, nombre o correo…",
  totalText: (total: number) => `${total} ${total === 1 ? "usuario" : "usuarios"}`,
  scrollX: 900,
  addButton: "Agregar usuario",
  fullName: (user: UserListItem) => `${user.name} ${user.lastName}`,
  rowActionsLabel: (user: UserListItem) => `Opciones de ${user.username}`,
  statusAction: (user: UserListItem) => (user.isActive ? "Desactivar" : "Activar"),
  statusChanged: (user: UserListItem) => (user.isActive ? "Usuario desactivado." : "Usuario activado."),
  deactivateTitle: (user: UserListItem) => `¿Desactivar a ${user.username}?`,
  deactivateContent:
    "No podrá iniciar sesión y se cerrarán sus sesiones abiertas. Sus ventas, movimientos y cierres no cambian.",
};

type UserRowHandlers = {
  currentUserId: number | undefined;
  onDetail: (user: UserListItem) => void;
  onEdit: (user: UserListItem) => void;
  onChangeStatus: (user: UserListItem) => void;
};

export function userRowActions({ currentUserId, onDetail, onEdit, onChangeStatus }: UserRowHandlers): RowAction<UserListItem>[] {
  return [
    { key: "detail", label: "Ver detalle", onClick: onDetail },
    { key: "edit", label: "Editar", onClick: onEdit },
    {
      key: "status",
      label: usersList.statusAction,
      danger: (user) => user.isActive,
      // The API rejects deactivating yourself
      hidden: (user) => user.id === currentUserId,
      onClick: onChangeStatus,
    },
  ];
}

export const initialUserFilters: UserFilters = {
  page: 1,
  pageSize: 10,
  role: null,
  isActive: null,
};

export const userColumns: TableColumnsType<UserListItem> = [
  {
    title: "Usuario",
    key: UserOrderBy.Username,
    dataIndex: "username",
    sorter: true,
    render: (username: string) => <strong>{username}</strong>,
  },
  {
    title: "Nombre",
    key: UserOrderBy.Name,
    sorter: true,
    render: (_: unknown, user: UserListItem) => usersList.fullName(user),
  },
  {
    title: "Correo",
    key: UserOrderBy.Email,
    dataIndex: "email",
    sorter: true,
    render: (email: string) => <span className="product-id">{email}</span>,
  },
  {
    title: "Rol",
    dataIndex: "role",
    width: 150,
    render: (role: UserRole) => <span className="soft-label">{USER_ROLE_LABELS[role]}</span>,
  },
  {
    title: "Estado",
    dataIndex: "isActive",
    align: "center",
    width: 110,
    render: (isActive: boolean) => <IsActiveStatusText active={isActive} />,
  },
];

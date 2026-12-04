import { USER_ROLE_LABELS } from "../../../shared/constants/role.labels";
import type { UserListItem } from "../../../shared/types/user.types";
import { IsActiveStatusText } from "../../../shared/ui/atoms/StatusText";
import { RowActionsMenu, type RowAction } from "../../../shared/ui/molecules/RowActionsMenu";
import { usersList } from "./config";

// Content of one user card in the mobile list; AppCardList draws the card around it.
export function UserCard({ user, actions }: { user: UserListItem; actions: RowAction<UserListItem>[] }) {
  return (
    <>
      <div className="product-card-top">
        <div>
          <strong>{usersList.fullName(user)}</strong>
          <span className="product-id">
            {user.username} · {user.email}
          </span>
        </div>
        <span className="soft-label">{USER_ROLE_LABELS[user.role]}</span>
      </div>
      <div className="product-card-bottom">
        <IsActiveStatusText active={user.isActive} />
        <RowActionsMenu row={user} actions={actions} ariaLabel={usersList.rowActionsLabel(user)} />
      </div>
    </>
  );
}

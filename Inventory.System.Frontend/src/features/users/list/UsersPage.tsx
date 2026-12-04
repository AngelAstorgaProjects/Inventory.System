import { useState } from "react";
import { App, Button } from "antd";
import { PlusOutlined } from "@ant-design/icons";
import { useSession } from "../../auth/session/useSession";
import { usePaginatedList } from "../../../shared/hooks/usePaginatedList";
import type { UserListItem, UserOrderBy } from "../../../shared/types/user.types";
import { useFeedback } from "../../../shared/useFeedback";
import { IsActiveFilter } from "../../../shared/ui/molecules/IsActiveFilter";
import { UserRoleFilter } from "../../../shared/ui/molecules/UserRoleFilter";
import { AppRecordViewer } from "../../../shared/ui/organisms/AppRecordViewer";
import { tableChangeToFilters } from "../../../shared/utils/pagination";
import { UserDetailModal } from "../detail/UserDetailModal";
import { UserFormModal } from "../form/UserFormModal";
import { getUsers, setUserStatus } from "../usersApi";
import { initialUserFilters, userColumns, userRowActions, usersList } from "./config";
import { UserCard } from "./UserCard";

type FormState = { user?: UserListItem } | null;

export function UsersPage() {
  const currentUserId = useSession().user?.id;
  const feedback = useFeedback();
  const { modal } = App.useApp();
  const { data, filters, loading, error, updateFilters, reload } = usePaginatedList(getUsers, initialUserFilters);
  const [form, setForm] = useState<FormState>(null);
  const [detailId, setDetailId] = useState<number | null>(null);

  function changeStatus(user: UserListItem) {
    const run = () => feedback(() => setUserStatus(user.id, !user.isActive).then(reload), usersList.statusChanged(user));

    if (!user.isActive) {
      void run();
      return;
    }
    modal.confirm({
      title: usersList.deactivateTitle(user),
      content: usersList.deactivateContent,
      okText: "Desactivar",
      okButtonProps: { danger: true },
      onOk: run,
    });
  }

  function saved() {
    // A new user goes to the first page; an edited one stays where it is.
    if (form?.user) reload();
    else updateFilters({ page: 1 });
    setForm(null);
  }

  const rowActions = userRowActions({
    currentUserId,
    onDetail: (user) => setDetailId(user.id),
    onEdit: (user) => setForm({ user }),
    onChangeStatus: changeStatus,
  });

  return (
    <>
      <AppRecordViewer
        error={error?.message}
        header={{
          title: usersList.title,
          actions: (
            <Button type="primary" icon={<PlusOutlined />} onClick={() => setForm({})}>
              {usersList.addButton}
            </Button>
          ),
          searchPlaceholder: usersList.searchPlaceholder,
          searchCallback: (search) => updateFilters({ search }),
          filters: (
            <>
              <UserRoleFilter value={filters.role} onChange={(role) => updateFilters({ role })} />
              <IsActiveFilter value={filters.isActive} onChange={(isActive) => updateFilters({ isActive })} />
            </>
          ),
          onClearFilters: () => updateFilters({ role: initialUserFilters.role, isActive: initialUserFilters.isActive }),
        }}
        table={{
          data,
          columns: userColumns,
          rowKey: "id",
          loading,
          rowActions,
          rowActionsLabel: usersList.rowActionsLabel,
          scroll: { x: usersList.scrollX },
          onChange: (pagination, _filters, sorter, extra) =>
            updateFilters(tableChangeToFilters<UserOrderBy, UserListItem>(pagination, sorter, extra)),
          pagination: {
            showSizeChanger: false,
            showTotal: usersList.totalText,
          },
        }}
        cards={{
          render: (user) => <UserCard user={user} actions={rowActions} />,
          onPageChange: (page) => updateFilters({ page }),
          totalText: usersList.totalText,
        }}
      />
      {form && (
        <UserFormModal
          user={form.user}
          isSelf={form.user?.id === currentUserId}
          onSaved={saved}
          onClose={() => setForm(null)}
        />
      )}
      {detailId !== null && <UserDetailModal userId={detailId} onClose={() => setDetailId(null)} />}
    </>
  );
}

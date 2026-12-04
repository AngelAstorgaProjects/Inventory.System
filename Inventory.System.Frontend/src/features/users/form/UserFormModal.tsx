import { App, Col, Form, Input, Row, Select } from "antd";
import { USER_ROLE_LABELS } from "../../../shared/constants/role.labels";
import {
  UserRole,
  type CreateUserRequest,
  type UpdateUserRequest,
  type UserListItem,
} from "../../../shared/types/user.types";
import { AppFormModal } from "../../../shared/ui/organisms/AppFormModal";
import { createUser, updateUser } from "../usersApi";
import {
  cannotRemoveOwnAdminRoleCode,
  emailAlreadyExistsCode,
  toUpdateRequest,
  userFormRules,
  userFormText,
  usernameAlreadyExistsCode,
} from "./config";

type UserFormModalProps = {
  // Missing when creating
  user?: UserListItem;
  // True when the admin edits their own user: the role cannot change
  isSelf?: boolean;
  onSaved: () => void;
  onClose: () => void;
};

const roleOptions = Object.values(UserRole).map((role) => ({ value: role, label: USER_ROLE_LABELS[role] }));

export function UserFormModal({ user, isSelf = false, onSaved, onClose }: UserFormModalProps) {
  const { message } = App.useApp();

  async function save(values: UpdateUserRequest) {
    if (user) await updateUser(user.id, toUpdateRequest(values));
    else await createUser(values as CreateUserRequest);
    void message.success(user ? userFormText.updated : userFormText.created);
    onSaved();
  }

  return (
    <AppFormModal<UpdateUserRequest>
      title={user ? userFormText.editTitle : userFormText.createTitle}
      submitText={user ? userFormText.editButton : userFormText.createButton}
      initialValues={
        user
          ? { username: user.username, name: user.name, lastName: user.lastName, email: user.email, role: user.role }
          : { role: UserRole.Clerk }
      }
      fieldErrors={{
        [usernameAlreadyExistsCode]: "username",
        [emailAlreadyExistsCode]: "email",
        [cannotRemoveOwnAdminRoleCode]: "role",
      }}
      onSubmit={save}
      onClose={onClose}
    >
      <Row gutter={20}>
        <Col xs={24} md={12}>
          <Form.Item name="name" label="Nombre" rules={userFormRules.name}>
            <Input placeholder="Ej. Ana" autoFocus />
          </Form.Item>
        </Col>
        <Col xs={24} md={12}>
          <Form.Item name="lastName" label="Apellido" rules={userFormRules.lastName}>
            <Input placeholder="Ej. López" />
          </Form.Item>
        </Col>
        <Col xs={24} md={12}>
          <Form.Item name="username" label="Nombre de usuario" rules={userFormRules.username}>
            <Input placeholder="Ej. ana.lopez" autoComplete="off" />
          </Form.Item>
        </Col>
        <Col xs={24} md={12}>
          <Form.Item name="email" label="Correo electrónico" rules={userFormRules.email}>
            <Input type="email" placeholder="nombre@negocio.com" autoComplete="off" />
          </Form.Item>
        </Col>
        <Col xs={24} md={12}>
          <Form.Item
            name="role"
            label="Rol"
            rules={userFormRules.role}
            extra={isSelf ? userFormText.ownRoleNote : undefined}
          >
            <Select options={roleOptions} disabled={isSelf} />
          </Form.Item>
        </Col>
        <Col xs={24} md={12}>
          <Form.Item
            name="password"
            label={user ? "Nueva contraseña" : "Contraseña"}
            rules={user ? userFormRules.changedPassword : userFormRules.newPassword}
            extra={user ? userFormText.passwordNote : undefined}
          >
            <Input.Password autoComplete="new-password" />
          </Form.Item>
        </Col>
      </Row>
    </AppFormModal>
  );
}

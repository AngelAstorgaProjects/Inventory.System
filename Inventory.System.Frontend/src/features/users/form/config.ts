import type { Rule } from "antd/es/form";
import type { UpdateUserRequest } from "../../../shared/types/user.types";

// Same limits as the User entity and the users table in the API.
const usernameMaxLength = 50;
const nameMaxLength = 100;
const emailMaxLength = 100;
const passwordMinLength = 8;
const passwordMaxLength = 128;

export const usernameAlreadyExistsCode = "user.username_already_exists";
export const emailAlreadyExistsCode = "user.email_already_exists";
export const cannotRemoveOwnAdminRoleCode = "user.cannot_remove_own_admin_role";

const passwordLength: Rule = {
  min: passwordMinLength,
  max: passwordMaxLength,
  message: `La contraseña debe tener entre ${passwordMinLength} y ${passwordMaxLength} caracteres.`,
};

export const userFormRules: Record<"username" | "name" | "lastName" | "email" | "role" | "newPassword" | "changedPassword", Rule[]> = {
  username: [
    { required: true, whitespace: true, message: "Escribe el nombre de usuario." },
    { max: usernameMaxLength, message: `El usuario admite máximo ${usernameMaxLength} caracteres.` },
  ],
  name: [
    { required: true, whitespace: true, message: "Escribe el nombre." },
    { max: nameMaxLength, message: `El nombre admite máximo ${nameMaxLength} caracteres.` },
  ],
  lastName: [
    { required: true, whitespace: true, message: "Escribe el apellido." },
    { max: nameMaxLength, message: `El apellido admite máximo ${nameMaxLength} caracteres.` },
  ],
  email: [
    { required: true, whitespace: true, message: "Escribe el correo." },
    { type: "email", message: "Escribe un correo válido." },
    { max: emailMaxLength, message: `El correo admite máximo ${emailMaxLength} caracteres.` },
  ],
  role: [{ required: true, message: "Elige un rol." }],
  newPassword: [{ required: true, message: "Escribe la contraseña." }, passwordLength],
  // Optional when editing: empty keeps the current password
  changedPassword: [passwordLength],
};

// An empty password field on edit means "keep the current one", so it is not sent.
export function toUpdateRequest(values: UpdateUserRequest): UpdateUserRequest {
  const { password, ...rest } = values;
  return password ? { ...rest, password } : rest;
}

export const userFormText = {
  createTitle: "Agregar usuario",
  editTitle: "Editar usuario",
  createButton: "Agregar usuario",
  editButton: "Guardar cambios",
  created: "Usuario agregado.",
  updated: "Usuario actualizado.",
  passwordNote: "Déjala vacía para conservar la contraseña actual.",
  ownRoleNote: "No puedes quitarte el rol de administrador.",
};

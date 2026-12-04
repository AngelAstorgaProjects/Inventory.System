import { apiRequest, jsonBody, toQueryString } from "../../shared/api/apiRequest.ts";
import type { PaginationResult } from "../../shared/types/pagination.types";
import type {
  CreatedUserResponse,
  CreateUserRequest,
  UpdateUserRequest,
  UserDetail,
  UserFilters,
  UserListItem,
} from "../../shared/types/user.types";

const users = "/api/users";

export function getUsers(filters: UserFilters, signal?: AbortSignal) {
  return apiRequest<PaginationResult<UserListItem>>(users + toQueryString(filters), { signal });
}

export function getUser(id: number) {
  return apiRequest<UserDetail>(`${users}/${id}`);
}

export function createUser(user: CreateUserRequest) {
  return apiRequest<CreatedUserResponse>(users, jsonBody("POST", user));
}

export function updateUser(id: number, user: UpdateUserRequest) {
  return apiRequest<void>(`${users}/${id}`, jsonBody("PUT", user));
}

export function setUserStatus(id: number, isActive: boolean) {
  return apiRequest<void>(`${users}/${id}/status`, jsonBody("PATCH", { isActive }));
}

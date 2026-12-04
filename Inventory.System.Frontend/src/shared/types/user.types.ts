import type { PaginationFilters, SortDirection } from "./pagination.types";

// Values must match the UserRole enum of the API.
export enum UserRole {
  Administrator = "Administrator",
  Clerk = "Clerk",
}

export type User = {
  id: number;
  name: string;
  lastName: string;
  role: UserRole;
};

// Values must match the UserOrderBy enum of the API.
export enum UserOrderBy {
  Username = "Username",
  Name = "Name",
  Email = "Email",
}

export type UserFilters = PaginationFilters & {
  role: UserRole | null;
  isActive: boolean | null;
  orderBy?: UserOrderBy;
  orderDirection?: SortDirection;
};

export type UserListItem = {
  id: number;
  username: string;
  name: string;
  lastName: string;
  email: string;
  role: UserRole;
  isActive: boolean;
};

export type UserDetail = UserListItem & {
  createdAt: string;
  updatedAt: string;
};

export type CreateUserRequest = {
  username: string;
  name: string;
  lastName: string;
  email: string;
  role: UserRole;
  password: string;
};

// Without password the API keeps the current one.
export type UpdateUserRequest = Omit<CreateUserRequest, "password"> & {
  password?: string;
};

export type CreatedUserResponse = {
  id: number;
};

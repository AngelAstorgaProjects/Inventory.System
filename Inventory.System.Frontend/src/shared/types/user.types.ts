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

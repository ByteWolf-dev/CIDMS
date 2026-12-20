export type Role = 'Employee' | 'Reviewer' | 'Admin';

export interface User {
  id: string;
  email: string;
  displayName: string;
  roles: Role[];
}

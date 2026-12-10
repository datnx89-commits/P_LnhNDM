export type UserRole = 'GUEST' | 'LECTURER' | 'STUDENT' | 'ADMIN';

export interface SessionUser {
  id: string;
  fullName: string;
  email: string;
  role: UserRole;
  isLocked?: boolean;
}

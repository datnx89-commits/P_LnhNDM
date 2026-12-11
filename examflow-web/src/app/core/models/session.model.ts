export type UserRole = 'GUEST' | 'LECTURER' | 'STUDENT' | 'ADMIN';

export interface SessionUser {
  id: number | string;
  fullName: string;
  email: string;
  role: UserRole;
  status?: string;
  avatarUrl?: string | null;
  phone?: string | null;
}

export interface AuthResponse {
  accessToken: string;
  user: SessionUser;
}

export interface GoogleLoginResponse {
  requiresRoleSelection: boolean;
  onboardingToken?: string | null;
  accessToken?: string | null;
  user?: SessionUser | null;
}

export interface ApiProblemDetails {
  title?: string;
  status?: number;
  detail?: string;
}

import { computed, Injectable, signal } from '@angular/core';
import { AuthResponse, SessionUser, UserRole } from '@core/models/session.model';

const USER_KEY = 'examflow.session.user';
const ACCESS_TOKEN_KEY = 'examflow.session.accessToken';
const ONBOARDING_TOKEN_KEY = 'examflow.google.onboardingToken';

@Injectable({ providedIn: 'root' })
export class SessionService {
  private readonly _user = signal<SessionUser | null>(this.loadInitialUser());
  private readonly _accessToken = signal<string | null>(this.readStorage(ACCESS_TOKEN_KEY));
  private readonly _unreadCount = signal<number>(0);

  readonly user = this._user.asReadonly();
  readonly accessToken = this._accessToken.asReadonly();
  readonly unreadNotificationCount = this._unreadCount.asReadonly();

  readonly isLoggedIn = computed(() => this._user() !== null && !!this._accessToken());
  readonly role = computed<UserRole>(() => this._user()?.role ?? 'GUEST');
  readonly displayName = computed(() => this._user()?.fullName ?? 'Khách');
  readonly displayEmail = computed(() => this._user()?.email ?? 'Chưa đăng nhập');

  readonly workspaceUrl = computed(() => {
    switch (this.role()) {
      case 'STUDENT':
        return '/student/library';
      case 'ADMIN':
        return '/admin/dashboard';
      case 'LECTURER':
        return '/lecturer/repository';
      default:
        return '/auth/login';
    }
  });

  readonly initials = computed(() => {
    const parts = this.displayName().trim().split(/\s+/).filter(Boolean);
    if (parts.length >= 2) {
      return `${parts[parts.length - 2][0]}${parts[parts.length - 1][0]}`.toUpperCase();
    }
    return parts.length === 1 ? parts[0][0].toUpperCase() : 'EF';
  });

  setAuthSession(auth: AuthResponse): void {
    this._accessToken.set(auth.accessToken);
    this._user.set(auth.user);

    this.writeStorage(ACCESS_TOKEN_KEY, auth.accessToken);
    this.writeStorage(USER_KEY, JSON.stringify(auth.user));
    this.clearOnboardingToken();
  }

  setUser(user: SessionUser): void {
    this._user.set(user);
    this.writeStorage(USER_KEY, JSON.stringify(user));
  }

  setUnreadNotificationCount(count: number): void {
    this._unreadCount.set(Math.max(0, count));
  }

  setOnboardingToken(token: string): void {
    try {
      sessionStorage.setItem(ONBOARDING_TOKEN_KEY, token);
    } catch {
      // Ignore storage errors
    }
  }

  getOnboardingToken(): string | null {
    try {
      return sessionStorage.getItem(ONBOARDING_TOKEN_KEY);
    } catch {
      return null;
    }
  }

  clearOnboardingToken(): void {
    try {
      sessionStorage.removeItem(ONBOARDING_TOKEN_KEY);
    } catch {
      // Ignore storage errors
    }
  }

  logout(): void {
    this._user.set(null);
    this._accessToken.set(null);
    this._unreadCount.set(0);

    this.removeStorage(USER_KEY);
    this.removeStorage(ACCESS_TOKEN_KEY);
    this.clearOnboardingToken();
  }

  private loadInitialUser(): SessionUser | null {
    const raw = this.readStorage(USER_KEY);
    if (!raw) return null;
    try {
      return JSON.parse(raw) as SessionUser;
    } catch {
      return null;
    }
  }

  private readStorage(key: string): string | null {
    try {
      return sessionStorage.getItem(key);
    } catch {
      return null;
    }
  }

  private writeStorage(key: string, value: string): void {
    try {
      sessionStorage.setItem(key, value);
    } catch {
      // Ignore storage errors
    }
  }

  private removeStorage(key: string): void {
    try {
      sessionStorage.removeItem(key);
    } catch {
      // Ignore storage errors
    }
  }
}

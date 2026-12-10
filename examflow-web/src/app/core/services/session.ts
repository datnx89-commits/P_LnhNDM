import { computed, Injectable, signal } from '@angular/core';
import { SessionUser, UserRole } from '@core/models/session.model';

const STORAGE_KEY = 'examflow.session.user';

const DEMO_USERS: Record<string, SessionUser> = {
  'tuan.nguyen@examflow.edu.vn': {
    id: 'usr-lecturer-01',
    fullName: 'TS. Nguyễn Minh Tuấn',
    email: 'tuan.nguyen@examflow.edu.vn',
    role: 'LECTURER',
  },
  'vy.tran@student.examflow.edu.vn': {
    id: 'usr-student-01',
    fullName: 'Trần Thảo Vy',
    email: 'vy.tran@student.examflow.edu.vn',
    role: 'STUDENT',
  },
  'phuc.admin@examflow.edu.vn': {
    id: 'usr-admin-01',
    fullName: 'Lê Hoàng Phúc',
    email: 'phuc.admin@examflow.edu.vn',
    role: 'ADMIN',
  },
  'nam.le@student.examflow.edu.vn': {
    id: 'usr-student-locked',
    fullName: 'Lê Văn Nam',
    email: 'nam.le@student.examflow.edu.vn',
    role: 'STUDENT',
    isLocked: true,
  },
};

@Injectable({ providedIn: 'root' })
export class SessionService {
  private readonly _user = signal<SessionUser | null>(this.loadInitialUser());

  readonly user = this._user.asReadonly();
  readonly isLoggedIn = computed(() => this._user() !== null);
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

  loginWithDemo(
    email: string,
    password: string,
  ): { ok: boolean; error?: string; user?: SessionUser } {
    const normalized = email.trim().toLowerCase();
    const account = DEMO_USERS[normalized];

    if (!account || password !== 'ExamFlow@2026') {
      return { ok: false, error: 'Email hoặc mật khẩu không chính xác.' };
    }
    if (account.isLocked) {
      return { ok: false, error: 'Tài khoản của bạn đang bị khóa bởi Quản trị viên.' };
    }

    this.setUser(account);
    return { ok: true, user: account };
  }

  setUser(user: SessionUser): void {
    this._user.set(user);
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(user));
    } catch {
      // Ignore storage errors in restricted contexts
    }
  }

  switchRole(role: Exclude<UserRole, 'GUEST'>): void {
    const byRole = Object.values(DEMO_USERS).find((u) => u.role === role && !u.isLocked);
    if (byRole) {
      this.setUser(byRole);
    }
  }

  logout(): void {
    this._user.set(null);
    try {
      localStorage.removeItem(STORAGE_KEY);
    } catch {
      // Ignore storage errors
    }
  }

  private loadInitialUser(): SessionUser | null {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      return raw ? (JSON.parse(raw) as SessionUser) : null;
    } catch {
      return null;
    }
  }
}

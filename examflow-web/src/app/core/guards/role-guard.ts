import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { UserRole } from '@core/models/session.model';
import { SessionService } from '@core/services/session';

// BR-03: Chặn truy cập trái vai trò và điều hướng về đúng trang quyền hạn của tài khoản.
export function roleGuard(allowedRoles: Exclude<UserRole, 'GUEST'>[]): CanActivateFn {
  return (_route, state) => {
    const session = inject(SessionService);
    const router = inject(Router);

    if (!session.isLoggedIn()) {
      return router.createUrlTree(['/auth/login'], {
        queryParams: { returnUrl: state.url },
      });
    }

    const currentRole = session.role();
    if (currentRole !== 'GUEST' && allowedRoles.includes(currentRole)) {
      return true;
    }

    return router.parseUrl(session.workspaceUrl());
  };
}

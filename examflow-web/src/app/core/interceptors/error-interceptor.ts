import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { ApiProblemDetails } from '@core/models/session.model';
import { SessionService } from '@core/services/session';
import { ToastService } from '@core/services/toast';

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const session = inject(SessionService);
  const router = inject(Router);
  const toast = inject(ToastService);

  return next(req).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse) {
        const problem = error.error as ApiProblemDetails | null;
        const message = problem?.detail || 'Không thể kết nối máy chủ hoặc thao tác thất bại.';

        const isAuthEndpoint = req.url.includes('/auth/');
        if (error.status === 0 && !isAuthEndpoint) {
          toast.show('Không thể kết nối đến máy chủ. Vui lòng kiểm tra Backend đã chạy chưa.', 'danger');
        } else if (error.status === 401 && !isAuthEndpoint && session.isLoggedIn()) {
          // BR-04: Phiên đã bị thu hồi hoặc tài khoản vừa bị khóa.
          session.logout();
          toast.show('Phiên đăng nhập đã hết hiệu lực. Vui lòng đăng nhập lại.', 'warning');
          router.navigateByUrl('/auth/login');
        } else if (error.status >= 500) {
          toast.show(message, 'danger');
        }
      }

      return throwError(() => error);
    }),
  );
};

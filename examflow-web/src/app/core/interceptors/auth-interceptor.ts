import { HttpClient, HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { environment } from '@env/environment';
import { AuthResponse } from '@core/models/session.model';
import { SessionService } from '@core/services/session';

const PUBLIC_AUTH_PATHS = [
  '/auth/login',
  '/auth/register',
  '/auth/verify-email',
  '/auth/resend-verification',
  '/auth/google',
  '/auth/google/complete-role',
  '/auth/refresh',
  '/auth/forgot-password',
  '/auth/reset-password',
];

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const session = inject(SessionService);
  const http = inject(HttpClient);

  const isApiRequest = req.url.startsWith(environment.apiBaseUrl);
  const isPublicAuth = PUBLIC_AUTH_PATHS.some((path) => req.url.includes(path));

  if (!isApiRequest || isPublicAuth) {
    return next(req);
  }

  const token = session.accessToken();
  const authReq = token
    ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : req;

  return next(authReq).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse) || error.status !== 401 || !session.isLoggedIn()) {
        return throwError(() => error);
      }

      // Tự động gọi refresh bằng HttpOnly Cookie (withCredentials: true) khi accessToken hết hạn.
      return http
        .post<AuthResponse>(`${environment.apiBaseUrl}/auth/refresh`, {}, { withCredentials: true })
        .pipe(
          switchMap((refreshed) => {
            session.setAuthSession(refreshed);
            const retryReq = req.clone({
              setHeaders: { Authorization: `Bearer ${refreshed.accessToken}` },
            });
            return next(retryReq);
          }),
          catchError((refreshErr) => throwError(() => refreshErr)),
        );
    }),
  );
};

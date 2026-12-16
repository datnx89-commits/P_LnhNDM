import { HttpClient, HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Observable, catchError, finalize, shareReplay, switchMap, tap, throwError } from 'rxjs';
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

// Dùng chung 1 request refresh khi nhiều API cùng bị 401 lúc tải trang (tránh rotate đè nhau).
let refreshInFlight$: Observable<AuthResponse> | null = null;

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const session = inject(SessionService);
  const http = inject(HttpClient);

  const isApiRequest = req.url.startsWith(environment.apiBaseUrl);
  const isPublicAuth = PUBLIC_AUTH_PATHS.some((path) => req.url.includes(path));

  if (!isApiRequest || isPublicAuth) {
    return next(req);
  }

  const sentToken = session.accessToken();
  const authReq = sentToken
    ? req.clone({ setHeaders: { Authorization: `Bearer ${sentToken}` } })
    : req;

  return next(authReq).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse) || error.status !== 401 || !session.isLoggedIn()) {
        return throwError(() => error);
      }

      // Request gửi đi bằng token cũ nhưng phiên vừa được refresh xong → thử lại luôn bằng token mới.
      const latestToken = session.accessToken();
      if (sentToken && latestToken && latestToken !== sentToken) {
        return next(req.clone({ setHeaders: { Authorization: `Bearer ${latestToken}` } }));
      }

      if (!refreshInFlight$) {
        // Đặt tap và finalize trước shareReplay(1) để chỉ lưu phiên và reset đúng 1 lần khi HTTP refresh kết thúc.
        refreshInFlight$ = http
          .post<AuthResponse>(`${environment.apiBaseUrl}/auth/refresh`, {}, { withCredentials: true })
          .pipe(
            tap((refreshed) => session.setAuthSession(refreshed)),
            finalize(() => {
              refreshInFlight$ = null;
            }),
            shareReplay(1),
          );
      }

      return refreshInFlight$.pipe(
        switchMap((refreshed) =>
          next(req.clone({ setHeaders: { Authorization: `Bearer ${refreshed.accessToken}` } })),
        ),
      );
    }),
  );
};

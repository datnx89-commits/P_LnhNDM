import { HttpErrorResponse } from '@angular/common/http';
import { AfterViewInit, Component, DestroyRef, ElementRef, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ApiProblemDetails } from '@core/models/session.model';
import { SessionService } from '@core/services/session';
import { ToastService } from '@core/services/toast';
import { environment } from '@env/environment';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { AuthApiService } from '../../services/auth-api';

declare global {
  interface Window {
    google?: {
      accounts?: {
        id?: {
          initialize: (config: {
            client_id: string;
            callback: (response: { credential?: string }) => void;
          }) => void;
          renderButton: (element: HTMLElement, options: Record<string, unknown>) => void;
        };
      };
    };
  }
}

@Component({
  selector: 'ef-login-page',
  standalone: true,
  imports: [FormsModule, RouterLink, EfIcon],
  templateUrl: './login.html',
  styleUrl: './login.css',
})
export class LoginPage implements AfterViewInit {
  private readonly authApi = inject(AuthApiService);
  private readonly session = inject(SessionService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly googleBtnContainer = viewChild<ElementRef<HTMLElement>>('googleBtnContainer');

  protected readonly email = signal('');
  protected readonly password = signal('');
  protected readonly errorMessage = signal('');
  protected readonly submitting = signal(false);
  protected readonly returnUrl = signal(this.route.snapshot.queryParamMap.get('returnUrl') ?? '');

  ngAfterViewInit(): void {
    this.initGoogleButton();
  }

  protected submit(): void {
    this.errorMessage.set('');
    const email = this.email().trim();
    const password = this.password();

    if (!email || !password) {
      this.errorMessage.set('Vui lòng nhập đầy đủ Email và Mật khẩu.');
      return;
    }

    this.submitting.set(true);
    this.authApi
      .login({ email, password })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (auth) => {
          this.submitting.set(false);
          this.session.setAuthSession(auth);
          this.toast.show(`Chào mừng ${auth.user.fullName} quay trở lại!`, 'success');
          const target = this.safeReturnUrl(this.returnUrl()) ?? this.session.workspaceUrl();
          this.router.navigateByUrl(target);
        },
        error: (err: HttpErrorResponse) => {
          this.submitting.set(false);
          const problem = err.error as ApiProblemDetails | null;
          this.errorMessage.set(problem?.detail || 'Email hoặc mật khẩu không chính xác.');
        },
      });
  }

  private initGoogleButton(): void {
    const clientId = environment.googleClientId;
    const container = this.googleBtnContainer()?.nativeElement;
    const googleId = window.google?.accounts?.id;

    if (!clientId || !container || !googleId) {
      return;
    }

    googleId.initialize({
      client_id: clientId,
      callback: (response) => {
        if (response.credential) {
          this.handleGoogleCredential(response.credential);
        }
      },
    });

    googleId.renderButton(container, {
      theme: 'outline',
      size: 'large',
      width: container.offsetWidth || 360,
      text: 'continue_with',
      locale: 'vi',
    });
  }

  private handleGoogleCredential(idToken: string): void {
    this.errorMessage.set('');
    this.submitting.set(true);

    this.authApi
      .googleLogin(idToken)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.submitting.set(false);
          if (res.requiresRoleSelection && res.onboardingToken) {
            this.session.setOnboardingToken(res.onboardingToken);
            this.router.navigateByUrl('/auth/select-role');
            return;
          }

          if (res.accessToken && res.user) {
            this.session.setAuthSession({
              accessToken: res.accessToken,
              user: res.user,
            });
            this.toast.show(`Chào mừng ${res.user.fullName}!`, 'success');
            const target = this.safeReturnUrl(this.returnUrl()) ?? this.session.workspaceUrl();
            this.router.navigateByUrl(target);
          }
        },
        error: (err: HttpErrorResponse) => {
          this.submitting.set(false);
          const problem = err.error as ApiProblemDetails | null;
          this.errorMessage.set(problem?.detail || 'Đăng nhập Google thất bại.');
        },
      });
  }

  private safeReturnUrl(url: string): string | null {
    const trimmed = url.trim();
    if (!trimmed.startsWith('/') || trimmed.startsWith('//')) return null;
    return trimmed;
  }
}

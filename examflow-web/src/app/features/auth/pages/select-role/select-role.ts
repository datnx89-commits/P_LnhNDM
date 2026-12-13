import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { ApiProblemDetails } from '@core/models/session.model';
import { SessionService } from '@core/services/session';
import { ToastService } from '@core/services/toast';
import { AuthApiService } from '../../services/auth-api';

@Component({
  selector: 'ef-select-role-page',
  standalone: true,
  templateUrl: './select-role.html',
  styleUrl: './select-role.css',
})
export class SelectRolePage {
  private readonly authApi = inject(AuthApiService);
  private readonly session = inject(SessionService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly submitting = signal(false);

  protected chooseRole(role: 'LECTURER' | 'STUDENT'): void {
    const onboardingToken = this.session.getOnboardingToken();
    if (!onboardingToken) {
      this.toast.show('Phiên đăng nhập Google đã hết hạn. Vui lòng đăng nhập lại.', 'warning');
      this.router.navigateByUrl('/auth/login');
      return;
    }

    this.submitting.set(true);
    this.authApi
      .completeGoogleRole(onboardingToken, role)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (auth) => {
          this.submitting.set(false);
          this.session.setAuthSession(auth);
          this.toast.show(
            role === 'LECTURER'
              ? 'Đã kích hoạt không gian làm việc Giảng viên.'
              : 'Đã kích hoạt không gian ôn tập Sinh viên.',
            'success',
          );
          this.router.navigateByUrl(this.session.workspaceUrl());
        },
        error: (err: HttpErrorResponse) => {
          this.submitting.set(false);
          const problem = err.error as ApiProblemDetails | null;
          this.toast.show(problem?.detail || 'Không thể hoàn tất chọn vai trò.', 'danger');
          this.router.navigateByUrl('/auth/login');
        },
      });
  }
}

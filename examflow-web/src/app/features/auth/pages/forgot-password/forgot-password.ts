import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiProblemDetails } from '@core/models/session.model';
import { ToastService } from '@core/services/toast';
import { extractApiError } from '@shared/utils/http-error';
import { AuthApiService } from '../../services/auth-api';

@Component({
  selector: 'ef-forgot-password-page',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './forgot-password.html',
  styleUrl: './forgot-password.css',
})
export class ForgotPasswordPage {
  private readonly authApi = inject(AuthApiService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly email = signal('');
  protected readonly errorMessage = signal('');
  protected readonly submitting = signal(false);

  protected sendResetOtp(): void {
    this.errorMessage.set('');
    const email = this.email().trim();
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
      this.errorMessage.set('Vui lòng nhập email hợp lệ để nhận mã khôi phục.');
      return;
    }

    this.submitting.set(true);
    this.authApi
      .forgotPassword({ email })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.submitting.set(false);
          this.toast.show(res.message, 'success');
          this.router.navigate(['/auth/reset-password'], {
            queryParams: { email },
          });
        },
        error: (err: HttpErrorResponse) => {
          this.submitting.set(false);
          this.errorMessage.set(extractApiError(err, 'Không thể gửi yêu cầu khôi phục mật khẩu.'));
        },
      });
  }
}

import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ApiProblemDetails } from '@core/models/session.model';
import { ToastService } from '@core/services/toast';
import { extractApiError } from '@shared/utils/http-error';
import { AuthApiService } from '../../services/auth-api';

@Component({
  selector: 'ef-reset-password-page',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './reset-password.html',
  styleUrl: './reset-password.css',
})
export class ResetPasswordPage {
  private readonly authApi = inject(AuthApiService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly email = signal(this.route.snapshot.queryParamMap.get('email') || '');
  protected readonly otp = signal('');
  protected readonly password = signal('');
  protected readonly confirmPassword = signal('');
  protected readonly errorMessage = signal('');
  protected readonly submitting = signal(false);

  protected confirmResetPassword(): void {
    this.errorMessage.set('');
    const email = this.email().trim();
    const otp = this.otp().trim();
    const newPassword = this.password();

    if (!email) {
      this.errorMessage.set('Thiếu địa chỉ email khôi phục.');
      return;
    }
    if (!/^\d{6}$/.test(otp)) {
      this.errorMessage.set('Mã OTP khôi phục phải gồm đúng 6 chữ số.');
      return;
    }
    if (
      newPassword.length < 8 ||
      !/[A-Z]/.test(newPassword) ||
      !/[a-z]/.test(newPassword) ||
      !/\d/.test(newPassword)
    ) {
      this.errorMessage.set('Mật khẩu mới cần tối thiểu 8 ký tự, gồm chữ hoa, chữ thường và chữ số.');
      return;
    }
    if (newPassword !== this.confirmPassword()) {
      this.errorMessage.set('Xác nhận mật khẩu mới không khớp.');
      return;
    }

    this.submitting.set(true);
    this.authApi
      .resetPassword({ email, otp, newPassword })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.submitting.set(false);
          this.toast.show(res.message, 'success');
          this.router.navigateByUrl('/auth/login');
        },
        error: (err: HttpErrorResponse) => {
          this.submitting.set(false);
          this.errorMessage.set(extractApiError(err, 'Đặt lại mật khẩu thất bại.'));
        },
      });
  }
}

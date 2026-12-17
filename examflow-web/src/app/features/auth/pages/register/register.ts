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
  selector: 'ef-register-page',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './register.html',
  styleUrl: './register.css',
})
export class RegisterPage {
  private readonly authApi = inject(AuthApiService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly fullName = signal('');
  protected readonly email = signal('');
  protected readonly password = signal('');
  protected readonly confirmPassword = signal('');
  protected readonly role = signal<'STUDENT' | 'LECTURER'>('STUDENT');
  protected readonly errorMessage = signal('');
  protected readonly submitting = signal(false);

  protected registerAccount(): void {
    this.errorMessage.set('');
    const name = this.fullName().trim();
    const email = this.email().trim();
    const pwd = this.password();

    if (name.length < 2) {
      this.errorMessage.set('Vui lòng nhập họ và tên hợp lệ.');
      return;
    }
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
      this.errorMessage.set('Địa chỉ email không đúng định dạng.');
      return;
    }
    if (pwd.length < 8 || !/[A-Z]/.test(pwd) || !/[a-z]/.test(pwd) || !/\d/.test(pwd)) {
      this.errorMessage.set('Mật khẩu cần tối thiểu 8 ký tự, gồm chữ hoa, chữ thường và chữ số.');
      return;
    }
    if (pwd !== this.confirmPassword()) {
      this.errorMessage.set('Xác nhận mật khẩu không khớp.');
      return;
    }

    this.submitting.set(true);
    this.authApi
      .register({ fullName: name, email, password: pwd, role: this.role() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.submitting.set(false);
          this.toast.show(res.message, 'success');
          this.router.navigate(['/auth/verify-email'], {
            queryParams: { email },
          });
        },
        error: (err: HttpErrorResponse) => {
          this.submitting.set(false);
          this.errorMessage.set(extractApiError(err, 'Đăng ký tài khoản thất bại.'));
        },
      });
  }
}

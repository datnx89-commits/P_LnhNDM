import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';

@Component({
  selector: 'ef-forgot-password-page',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './forgot-password.html',
  styleUrl: './forgot-password.css',
})
export class ForgotPasswordPage {
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  protected readonly email = signal('');
  protected readonly errorMessage = signal('');

  protected submit(): void {
    this.errorMessage.set('');
    const email = this.email().trim();
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
      this.errorMessage.set('Vui lòng nhập email hợp lệ để nhận mã khôi phục.');
      return;
    }

    this.toast.show('Đã gửi mã OTP khôi phục mật khẩu (hiệu lực 15 phút).', 'success');
    this.router.navigate(['/auth/reset-password'], { queryParams: { email } });
  }
}

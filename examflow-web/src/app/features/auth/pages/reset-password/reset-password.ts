import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';

@Component({
  selector: 'ef-reset-password-page',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './reset-password.html',
  styleUrl: './reset-password.css',
})
export class ResetPasswordPage {
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly email = signal(
    this.route.snapshot.queryParamMap.get('email') || 'tuan.nguyen@examflow.edu.vn',
  );
  protected readonly otp = signal('123456');
  protected readonly password = signal('');
  protected readonly confirmPassword = signal('');
  protected readonly errorMessage = signal('');

  protected submit(): void {
    this.errorMessage.set('');
    if (!/^\d{6}$/.test(this.otp().trim())) {
      this.errorMessage.set('Mã OTP khôi phục phải gồm đúng 6 chữ số.');
      return;
    }
    if (this.password().length < 8) {
      this.errorMessage.set('Mật khẩu mới phải có tối thiểu 8 ký tự.');
      return;
    }
    if (this.password() !== this.confirmPassword()) {
      this.errorMessage.set('Xác nhận mật khẩu mới không khớp.');
      return;
    }

    this.toast.show('Đã cập nhật mật khẩu thành công. Vui lòng đăng nhập lại.', 'success');
    this.router.navigateByUrl('/auth/login');
  }
}

import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';

@Component({
  selector: 'ef-register-page',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './register.html',
  styleUrl: './register.css',
})
export class RegisterPage {
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  protected readonly fullName = signal('');
  protected readonly email = signal('');
  protected readonly password = signal('');
  protected readonly confirmPassword = signal('');
  protected readonly role = signal<'STUDENT' | 'LECTURER'>('STUDENT');
  protected readonly errorMessage = signal('');

  protected submit(): void {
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

    this.toast.show('Đã gửi mã OTP xác thực đến email của bạn.', 'success');
    this.router.navigate(['/auth/verify-email'], {
      queryParams: { email, role: this.role() },
    });
  }
}

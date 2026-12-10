import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { SessionService } from '@core/services/session';
import { ToastService } from '@core/services/toast';

@Component({
  selector: 'ef-verify-email-page',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './verify-email.html',
  styleUrl: './verify-email.css',
})
export class VerifyEmailPage {
  private readonly session = inject(SessionService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly email = signal(
    this.route.snapshot.queryParamMap.get('email') || 'khang.pham@student.examflow.edu.vn',
  );
  protected readonly otp = signal('123456');
  protected readonly errorMessage = signal('');

  protected submit(): void {
    this.errorMessage.set('');
    if (!/^\d{6}$/.test(this.otp().trim())) {
      this.errorMessage.set('Mã OTP phải gồm đúng 6 chữ số.');
      return;
    }

    const requestedRole = this.route.snapshot.queryParamMap.get('role');
    const role = requestedRole === 'LECTURER' ? 'LECTURER' : 'STUDENT';
    this.session.switchRole(role);
    this.toast.show('Xác thực Email thành công! Tài khoản đã được kích hoạt.', 'success');
    this.router.navigateByUrl(this.session.workspaceUrl());
  }

  protected resendOtp(): void {
    this.toast.show('Đã gửi lại mã xác thực OTP (Demo).', 'success');
  }
}

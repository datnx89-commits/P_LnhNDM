import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ApiProblemDetails } from '@core/models/session.model';
import { SessionService } from '@core/services/session';
import { ToastService } from '@core/services/toast';
import { AuthApiService } from '../../services/auth-api';

@Component({
  selector: 'ef-verify-email-page',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './verify-email.html',
  styleUrl: './verify-email.css',
})
export class VerifyEmailPage implements OnInit {
  private readonly authApi = inject(AuthApiService);
  private readonly session = inject(SessionService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  private cooldownTimer: ReturnType<typeof setInterval> | null = null;

  protected readonly email = signal(this.route.snapshot.queryParamMap.get('email') || '');
  protected readonly otp = signal('');
  protected readonly errorMessage = signal('');
  protected readonly submitting = signal(false);
  protected readonly resending = signal(false);
  protected readonly cooldown = signal(0);

  constructor() {
    this.destroyRef.onDestroy(() => this.clearCooldownTimer());
  }

  ngOnInit(): void {
    // Nếu vừa chuyển từ trang Đăng ký sang thì đếm ngược 60s ngay để tránh bấm gửi lại liên tục.
    if (this.route.snapshot.queryParamMap.get('email')) {
      this.startCooldown(60);
    }
  }

  protected submit(): void {
    this.errorMessage.set('');
    const email = this.email().trim();
    const otp = this.otp().trim();

    if (!email) {
      this.errorMessage.set('Thiếu địa chỉ email cần xác thực.');
      return;
    }
    if (!/^\d{6}$/.test(otp)) {
      this.errorMessage.set('Mã OTP phải gồm đúng 6 chữ số.');
      return;
    }

    this.submitting.set(true);
    this.authApi
      .verifyEmail({ email, otp })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (auth) => {
          this.submitting.set(false);
          this.session.setAuthSession(auth);
          this.toast.show('Xác thực Email thành công! Tài khoản đã được kích hoạt.', 'success');
          this.router.navigateByUrl(this.session.workspaceUrl());
        },
        error: (err: HttpErrorResponse) => {
          this.submitting.set(false);
          const problem = err.error as ApiProblemDetails | null;
          this.errorMessage.set(problem?.detail || 'Xác thực OTP thất bại.');
        },
      });
  }

  protected resendOtp(): void {
    if (this.cooldown() > 0 || this.resending()) {
      return;
    }

    const email = this.email().trim();
    if (!email) {
      this.errorMessage.set('Vui lòng nhập email để gửi lại mã OTP.');
      return;
    }

    this.resending.set(true);
    this.authApi
      .resendVerification(email)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.resending.set(false);
          this.startCooldown(60);
          this.toast.show(res.message, 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.resending.set(false);
          const problem = err.error as ApiProblemDetails | null;
          this.toast.show(problem?.detail || 'Không thể gửi lại mã OTP.', 'warning');
        },
      });
  }

  private startCooldown(seconds: number): void {
    this.clearCooldownTimer();
    this.cooldown.set(seconds);
    this.cooldownTimer = setInterval(() => {
      const next = this.cooldown() - 1;
      this.cooldown.set(Math.max(0, next));
      if (next <= 0) {
        this.clearCooldownTimer();
      }
    }, 1000);
  }

  private clearCooldownTimer(): void {
    if (this.cooldownTimer !== null) {
      clearInterval(this.cooldownTimer);
      this.cooldownTimer = null;
    }
  }
}

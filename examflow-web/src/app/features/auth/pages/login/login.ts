import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { SessionService } from '@core/services/session';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';

@Component({
  selector: 'ef-login-page',
  standalone: true,
  imports: [FormsModule, RouterLink, EfIcon],
  templateUrl: './login.html',
  styleUrl: './login.css',
})
export class LoginPage {
  private readonly session = inject(SessionService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly email = signal('tuan.nguyen@examflow.edu.vn');
  protected readonly password = signal('ExamFlow@2026');
  protected readonly errorMessage = signal('');
  protected readonly returnUrl = signal(this.route.snapshot.queryParamMap.get('returnUrl') ?? '');

  protected submit(): void {
    this.errorMessage.set('');
    const result = this.session.loginWithDemo(this.email(), this.password());
    if (!result.ok) {
      this.errorMessage.set(result.error ?? 'Đăng nhập thất bại.');
      return;
    }

    this.toast.show(`Chào mừng ${result.user?.fullName ?? 'bạn'} quay trở lại!`, 'success');
    const target = this.safeReturnUrl(this.returnUrl()) ?? this.session.workspaceUrl();
    this.router.navigateByUrl(target);
  }

  protected quickLogin(demoEmail: string): void {
    this.email.set(demoEmail);
    this.password.set('ExamFlow@2026');
    this.submit();
  }

  private safeReturnUrl(url: string): string | null {
    const trimmed = url.trim();
    if (!trimmed.startsWith('/') || trimmed.startsWith('//')) return null;
    return trimmed;
  }
}

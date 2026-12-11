import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { SessionService } from '@core/services/session';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';

@Component({
  selector: 'ef-profile-page',
  standalone: true,
  imports: [FormsModule, RouterLink, EfIcon],
  templateUrl: './profile.html',
  styleUrl: './profile.css',
})
export class ProfilePage {
  private readonly session = inject(SessionService);
  private readonly toast = inject(ToastService);

  protected readonly activeTab = signal<'info' | 'security'>('info');
  protected readonly fullName = signal(this.session.user()?.fullName ?? 'TS. Nguyễn Minh Tuấn');
  protected readonly phone = signal('0912 345 678');
  protected readonly avatarUrl = signal('');
  protected readonly email = computed(
    () => this.session.user()?.email ?? 'tuan.nguyen@examflow.edu.vn',
  );
  protected readonly googleEmail = computed(() => {
    const local = this.email().split('@')[0] || 'tuan.nguyen';
    return `${local}@gmail.com`;
  });

  protected readonly oldPassword = signal('');
  protected readonly newPassword = signal('');
  protected readonly confirmPassword = signal('');
  protected readonly passwordError = signal('');

  protected readonly backUrl = computed(() =>
    this.session.isLoggedIn() ? this.session.workspaceUrl() : '/lecturer/repository',
  );

  protected readonly roleLabel = computed(() => {
    switch (this.session.role()) {
      case 'ADMIN':
        return 'Quản trị viên';
      case 'STUDENT':
        return 'Sinh viên';
      default:
        return 'Giảng viên';
    }
  });

  protected readonly initials = computed(() => {
    const parts = this.fullName().trim().split(/\s+/).filter(Boolean);
    if (parts.length >= 2) {
      return `${parts[parts.length - 2][0]}${parts[parts.length - 1][0]}`.toUpperCase();
    }
    return parts.length === 1 ? parts[0][0].toUpperCase() : 'MT';
  });

  protected saveProfile(): void {
    const trimmed = this.fullName().trim();
    if (!trimmed) {
      this.toast.show('Họ và tên không được để trống.', 'warning');
      return;
    }

    const current = this.session.user();
    if (current) {
      this.session.setUser({ ...current, fullName: trimmed });
    }
    this.toast.show('Đã lưu thay đổi hồ sơ cá nhân.', 'success');
  }

  protected updatePassword(): void {
    this.passwordError.set('');
    if (!this.oldPassword()) {
      this.passwordError.set('Vui lòng nhập mật khẩu hiện tại.');
      return;
    }
    if (this.newPassword().length < 8) {
      this.passwordError.set('Mật khẩu mới cần tối thiểu 8 ký tự.');
      return;
    }
    if (this.newPassword() !== this.confirmPassword()) {
      this.passwordError.set('Xác nhận mật khẩu mới không khớp.');
      return;
    }

    this.oldPassword.set('');
    this.newPassword.set('');
    this.confirmPassword.set('');
    this.toast.show('Đổi mật khẩu thành công!', 'success');
  }
}

import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiProblemDetails } from '@core/models/session.model';
import { SessionService } from '@core/services/session';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { extractApiError } from '@shared/utils/http-error';
import { AccountApiService } from '../../services/account-api';

@Component({
  selector: 'ef-profile-page',
  standalone: true,
  imports: [FormsModule, RouterLink, EfIcon],
  templateUrl: './profile.html',
  styleUrl: './profile.css',
})
export class ProfilePage implements OnInit {
  private readonly accountApi = inject(AccountApiService);
  private readonly session = inject(SessionService);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly activeTab = signal<'info' | 'security'>('info');
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly uploadingAvatar = signal(false);

  protected readonly fullName = signal(this.session.user()?.fullName ?? '');
  protected readonly phone = signal(this.session.user()?.phone ?? '');
  protected readonly avatarUrl = signal(this.session.user()?.avatarUrl ?? '');
  protected readonly email = signal(this.session.user()?.email ?? '');
  protected readonly status = signal(this.session.user()?.status ?? 'ACTIVE');
  protected readonly hasPassword = signal(true);
  protected readonly googleEmail = signal<string | null>(null);
  protected readonly createdAt = signal('');
  protected readonly updatedAt = signal('');

  protected readonly oldPassword = signal('');
  protected readonly newPassword = signal('');
  protected readonly confirmPassword = signal('');
  protected readonly passwordError = signal('');

  protected readonly backUrl = computed(() =>
    this.session.isLoggedIn() ? this.session.workspaceUrl() : '/auth/login',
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
    return parts.length === 1 ? parts[0][0].toUpperCase() : 'EF';
  });

  ngOnInit(): void {
    this.loading.set(true);
    this.accountApi
      .getProfile()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (profile) => {
          this.loading.set(false);
          this.fullName.set(profile.fullName);
          this.phone.set(profile.phone ?? '');
          this.avatarUrl.set(profile.avatarUrl ?? '');
          this.email.set(profile.email);
          this.status.set(profile.status);
          this.hasPassword.set(profile.hasPassword);
          this.googleEmail.set(profile.googleEmail);
          this.createdAt.set(this.formatDate(profile.createdAt));
          this.updatedAt.set(this.formatDate(profile.updatedAt));
        },
        error: () => {
          this.loading.set(false);
        },
      });
  }

  protected saveProfile(): void {
    const trimmed = this.fullName().trim();
    if (trimmed.length < 2) {
      this.toast.show('Họ và tên cần có tối thiểu 2 ký tự.', 'warning');
      return;
    }

    this.saving.set(true);
    this.accountApi
      .updateProfile({
        fullName: trimmed,
        phone: this.phone().trim() || null,
        avatarUrl: this.avatarUrl().trim() || null,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (profile) => {
          this.saving.set(false);
          this.updatedAt.set(this.formatDate(profile.updatedAt));
          const current = this.session.user();
          if (current) {
            this.session.setUser({
              ...current,
              fullName: profile.fullName,
              phone: profile.phone,
              avatarUrl: profile.avatarUrl,
            });
          }
          this.toast.show('Đã lưu thay đổi hồ sơ cá nhân.', 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.saving.set(false);
          this.toast.show(extractApiError(err, 'Không thể cập nhật hồ sơ.'), 'danger');
        },
      });
  }

  protected onAvatarSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) return;

    if (!file.type.startsWith('image/')) {
      this.toast.show('Vui lòng chọn tệp hình ảnh (JPG, PNG, WEBP, GIF).', 'warning');
      return;
    }
    if (file.size > 2 * 1024 * 1024) {
      this.toast.show('Kích thước ảnh tối đa là 2MB.', 'warning');
      return;
    }

    this.uploadingAvatar.set(true);
    this.accountApi
      .uploadAvatar(file)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (profile) => {
          this.uploadingAvatar.set(false);
          this.avatarUrl.set(profile.avatarUrl ?? '');
          this.updatedAt.set(this.formatDate(profile.updatedAt));
          const current = this.session.user();
          if (current) {
            this.session.setUser({ ...current, avatarUrl: profile.avatarUrl });
          }
          this.toast.show('Đã cập nhật ảnh đại diện thành công.', 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.uploadingAvatar.set(false);
          this.toast.show(extractApiError(err, 'Tải ảnh đại diện thất bại.'), 'danger');
        },
      });
  }

  protected updatePassword(): void {
    this.passwordError.set('');
    if (!this.oldPassword()) {
      this.passwordError.set('Vui lòng nhập mật khẩu hiện tại.');
      return;
    }
    const nextPwd = this.newPassword();
    if (nextPwd.length < 8 || !/[A-Z]/.test(nextPwd) || !/[a-z]/.test(nextPwd) || !/\d/.test(nextPwd)) {
      this.passwordError.set('Mật khẩu mới cần tối thiểu 8 ký tự, gồm chữ hoa, chữ thường và chữ số.');
      return;
    }
    if (nextPwd !== this.confirmPassword()) {
      this.passwordError.set('Xác nhận mật khẩu mới không khớp.');
      return;
    }

    this.saving.set(true);
    this.accountApi
      .changePassword({
        currentPassword: this.oldPassword(),
        newPassword: nextPwd,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.saving.set(false);
          this.oldPassword.set('');
          this.newPassword.set('');
          this.confirmPassword.set('');
          this.toast.show(res.message, 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.saving.set(false);
          this.passwordError.set(extractApiError(err, 'Đổi mật khẩu thất bại.'));
        },
      });
  }

  private formatDate(iso: string): string {
    if (!iso) return '—';
    const d = new Date(iso);
    return Number.isNaN(d.getTime()) ? iso : d.toLocaleDateString('vi-VN');
  }
}

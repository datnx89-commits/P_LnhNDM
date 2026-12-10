import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import {
  AdminUser,
  AdminUserRole,
  AdminUserStatus,
  INITIAL_ADMIN_USERS,
} from '../../models/admin.mock';

@Component({
  selector: 'ef-admin-users',
  standalone: true,
  imports: [FormsModule, EfIcon],
  host: {
    '(document:keydown.escape)': 'closeModals()',
  },
  templateUrl: './users.html',
  styleUrl: './users.css',
})
export class AdminUsersPage {
  private readonly toast = inject(ToastService);

  protected readonly users = signal<AdminUser[]>(INITIAL_ADMIN_USERS);
  protected readonly query = signal('');
  protected readonly roleFilter = signal<'' | AdminUserRole>('');
  protected readonly statusFilter = signal<'' | AdminUserStatus>('');

  protected readonly createModalOpen = signal(false);
  protected readonly editingUser = signal<AdminUser | null>(null);
  protected readonly lockTarget = signal<AdminUser | null>(null);
  protected readonly formError = signal('');

  protected createForm = {
    fullName: '',
    email: '',
    password: 'ExamFlow@2026',
    role: 'LECTURER' as AdminUserRole,
  };

  protected editForm = {
    fullName: '',
    role: 'LECTURER' as AdminUserRole,
  };

  protected lockReason = '';

  protected readonly hasActiveFilter = computed(() =>
    Boolean(this.query().trim() || this.roleFilter() || this.statusFilter()),
  );

  protected readonly filteredUsers = computed(() => {
    const q = this.query().trim().toLowerCase();
    const role = this.roleFilter();
    const status = this.statusFilter();
    return this.users().filter((u) => {
      const matchQuery =
        !q || u.fullName.toLowerCase().includes(q) || u.email.toLowerCase().includes(q);
      const matchRole = !role || u.role === role;
      const matchStatus = !status || u.status === status;
      return matchQuery && matchRole && matchStatus;
    });
  });

  protected roleLabel(role: AdminUserRole): string {
    if (role === 'ADMIN') return 'Quản trị viên';
    return role === 'LECTURER' ? 'Giảng viên' : 'Sinh viên';
  }

  protected roleBadgeClass(role: AdminUserRole): string {
    if (role === 'ADMIN') return 'badge-ink';
    return role === 'LECTURER' ? 'badge-sky' : 'badge-emerald';
  }

  protected resetFilters(): void {
    this.query.set('');
    this.roleFilter.set('');
    this.statusFilter.set('');
  }

  protected openCreateModal(): void {
    this.formError.set('');
    this.createForm = { fullName: '', email: '', password: 'ExamFlow@2026', role: 'LECTURER' };
    this.createModalOpen.set(true);
  }

  protected openEditModal(user: AdminUser): void {
    this.formError.set('');
    this.editForm = { fullName: user.fullName, role: user.role };
    this.editingUser.set(user);
  }

  protected openLockModal(user: AdminUser): void {
    this.formError.set('');
    this.lockReason = '';
    this.lockTarget.set(user);
  }

  protected closeModals(): void {
    this.createModalOpen.set(false);
    this.editingUser.set(null);
    this.lockTarget.set(null);
    this.formError.set('');
  }

  protected submitCreateUser(): void {
    const fullName = this.createForm.fullName.trim();
    const email = this.createForm.email.trim().toLowerCase();
    if (!fullName || !email || !this.createForm.password.trim()) {
      this.formError.set('Vui lòng nhập đầy đủ họ tên, email và mật khẩu mặc định.');
      return;
    }
    if (this.users().some((u) => u.email.toLowerCase() === email)) {
      this.formError.set('Email này đã tồn tại trong hệ thống.');
      return;
    }
    const nextId = Math.max(0, ...this.users().map((u) => u.id)) + 1;
    this.users.update((list) => [
      {
        id: nextId,
        fullName,
        email,
        role: this.createForm.role,
        status: 'ACTIVE',
        tokenVersion: 1,
      },
      ...list,
    ]);
    this.closeModals();
    this.toast.show(`Đã tạo tài khoản ${fullName} & ghi Audit Log.`, 'success');
  }

  protected submitEditUser(): void {
    const target = this.editingUser();
    const fullName = this.editForm.fullName.trim();
    if (!target || !fullName) {
      this.formError.set('Họ và tên không được để trống.');
      return;
    }
    const roleChanged = target.role !== this.editForm.role;
    this.users.update((list) =>
      list.map((u) =>
        u.id === target.id
          ? {
              ...u,
              fullName,
              role: this.editForm.role,
              tokenVersion: roleChanged ? u.tokenVersion + 1 : u.tokenVersion,
            }
          : u,
      ),
    );
    this.closeModals();
    this.toast.show('Đã cập nhật thông tin & ghi Audit Log.', 'success');
  }

  protected submitLockToggle(): void {
    const target = this.lockTarget();
    const reason = this.lockReason.trim();
    if (!target) return;
    if (!reason) {
      this.formError.set('Vui lòng nhập lý do xác nhận để lưu vào Nhật ký hoạt động.');
      return;
    }
    const nextStatus: AdminUserStatus = target.status === 'ACTIVE' ? 'LOCKED' : 'ACTIVE';
    this.users.update((list) =>
      list.map((u) =>
        u.id === target.id
          ? {
              ...u,
              status: nextStatus,
              tokenVersion: u.tokenVersion + 1,
              lockReason: nextStatus === 'LOCKED' ? reason : undefined,
            }
          : u,
      ),
    );
    this.closeModals();
    this.toast.show(
      nextStatus === 'LOCKED'
        ? `Đã khóa tài khoản ${target.fullName} & ghi Audit Log.`
        : `Đã mở khóa tài khoản ${target.fullName} & ghi Audit Log.`,
      nextStatus === 'LOCKED' ? 'warning' : 'success',
    );
  }
}

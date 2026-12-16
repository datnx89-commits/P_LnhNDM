import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { SessionService } from '@core/services/session';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { AdminPaginationBar } from '../../components/admin-pagination/admin-pagination';
import {
  AdminPagination,
  AdminUser,
  AdminUserRole,
  AdminUserStatus,
  extractApiError,
} from '../../models/admin.model';
import { AdminApiService } from '../../services/admin-api';

const SUPER_ADMIN_EMAIL = 'admin@examflow.vn';

@Component({
  selector: 'ef-admin-users',
  standalone: true,
  imports: [FormsModule, EfIcon, AdminPaginationBar],
  host: {
    '(document:keydown.escape)': 'closeModals()',
  },
  templateUrl: './users.html',
  styleUrl: './users.css',
})
export class AdminUsersPage implements OnInit {
  private readonly adminApi = inject(AdminApiService);
  private readonly session = inject(SessionService);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly users = signal<AdminUser[]>([]);
  protected readonly pagination = signal<AdminPagination | null>(null);
  protected readonly loading = signal(true);
  protected readonly loadError = signal('');
  protected readonly submitting = signal(false);

  protected readonly query = signal('');
  protected readonly roleFilter = signal<'' | AdminUserRole>('');
  protected readonly statusFilter = signal<'' | AdminUserStatus>('');
  protected readonly page = signal(1);

  protected readonly createModalOpen = signal(false);
  protected readonly editingUser = signal<AdminUser | null>(null);
  protected readonly approvalTarget = signal<AdminUser | null>(null);
  protected readonly lockTarget = signal<AdminUser | null>(null);
  protected readonly deleteTarget = signal<AdminUser | null>(null);
  protected readonly formError = signal('');

  protected readonly isSuperAdmin = computed(
    () => (this.session.user()?.email ?? '').trim().toLowerCase() === SUPER_ADMIN_EMAIL,
  );

  protected createForm = {
    fullName: '',
    email: '',
    password: '',
    phone: '',
    role: 'LECTURER' as AdminUserRole,
  };

  protected editForm = {
    fullName: '',
    phone: '',
    role: 'LECTURER' as AdminUserRole,
  };

  protected lockReason = '';

  protected readonly hasActiveFilter = computed(() =>
    Boolean(this.query().trim() || this.roleFilter() || this.statusFilter()),
  );

  ngOnInit(): void {
    this.loadUsers();
  }

  protected loadUsers(targetPage = this.page()): void {
    this.page.set(targetPage);
    this.loading.set(true);
    this.loadError.set('');

    this.adminApi
      .getUsers({
        q: this.query().trim() || undefined,
        role: this.roleFilter() || undefined,
        status: this.statusFilter() || undefined,
        page: targetPage,
        pageSize: 20,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.users.set(res.items);
          this.pagination.set(res.pagination);
          this.loading.set(false);
        },
        error: (err) => {
          this.loading.set(false);
          this.loadError.set(extractApiError(err, 'Không thể tải danh sách người dùng.'));
        },
      });
  }

  protected applyFilters(): void {
    this.loadUsers(1);
  }

  protected resetFilters(): void {
    this.query.set('');
    this.roleFilter.set('');
    this.statusFilter.set('');
    this.loadUsers(1);
  }

  protected isSelf(user: AdminUser): boolean {
    const currentId = this.session.user()?.id;
    return currentId !== undefined && String(currentId) === String(user.id);
  }

  protected isSuperAdminUser(user: AdminUser): boolean {
    return user.email.trim().toLowerCase() === SUPER_ADMIN_EMAIL;
  }

  protected isAdminAccount(user: AdminUser): boolean {
    return user.role === 'ADMIN';
  }

  protected canModifyAccountState(user: AdminUser): boolean {
    return !this.isSelf(user)
      && !this.isSuperAdminUser(user)
      && (!this.isAdminAccount(user) || this.isSuperAdmin());
  }

  protected roleLabel(role: AdminUserRole): string {
    if (role === 'ADMIN') return 'Quản trị viên';
    return role === 'LECTURER' ? 'Giảng viên' : 'Sinh viên';
  }

  protected roleBadgeClass(role: AdminUserRole): string {
    if (role === 'ADMIN') return 'badge-ink';
    return role === 'LECTURER' ? 'badge-sky' : 'badge-emerald';
  }

  protected statusLabel(status: AdminUserStatus): string {
    if (status === 'ACTIVE') return 'Hoạt động';
    if (status === 'LOCKED') return 'Đã khóa';
    return 'Chờ xác thực';
  }

  protected statusBadgeClass(status: AdminUserStatus): string {
    if (status === 'ACTIVE') return 'badge-emerald';
    if (status === 'LOCKED') return 'badge-rose';
    return 'badge-amber';
  }

  protected openCreateModal(): void {
    this.formError.set('');
    this.createForm = { fullName: '', email: '', password: '', phone: '', role: 'LECTURER' };
    this.createModalOpen.set(true);
  }

  protected openEditModal(user: AdminUser): void {
    this.formError.set('');
    this.editForm = {
      fullName: user.fullName,
      phone: user.phone ?? '',
      role: user.role,
    };
    this.editingUser.set(user);
  }

  protected openLockModal(user: AdminUser): void {
    this.formError.set('');
    this.lockReason = '';
    this.lockTarget.set(user);
  }

  protected openApprovalModal(user: AdminUser): void {
    this.formError.set('');
    this.approvalTarget.set(user);
  }

  protected openDeleteModal(user: AdminUser): void {
    this.formError.set('');
    this.deleteTarget.set(user);
  }

  protected closeModals(): void {
    if (this.submitting()) return;
    this.createModalOpen.set(false);
    this.editingUser.set(null);
    this.approvalTarget.set(null);
    this.lockTarget.set(null);
    this.deleteTarget.set(null);
    this.formError.set('');
  }

  protected submitCreateUser(): void {
    const fullName = this.createForm.fullName.trim();
    const email = this.createForm.email.trim().toLowerCase();
    const password = this.createForm.password;
    if (!fullName || !email || !password) {
      this.formError.set('Vui lòng nhập đầy đủ họ tên, email và mật khẩu.');
      return;
    }

    this.submitting.set(true);
    this.formError.set('');
    this.adminApi
      .createUser({
        fullName,
        email,
        password,
        phone: this.createForm.phone.trim() || null,
        role: this.createForm.role,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (created) => {
          this.submitting.set(false);
          this.createModalOpen.set(false);
          this.toast.show(`Đã tạo tài khoản ${created.fullName}.`, 'success');
          this.loadUsers(1);
        },
        error: (err) => {
          this.submitting.set(false);
          this.formError.set(extractApiError(err, 'Không thể tạo tài khoản.'));
        },
      });
  }

  protected submitEditUser(): void {
    const target = this.editingUser();
    if (!target) return;

    const payload = this.isSuperAdmin()
      ? {
          fullName: this.editForm.fullName.trim(),
          phone: this.editForm.phone.trim(),
          role: this.editForm.role,
        }
      : {
          role: this.editForm.role,
        };

    if (this.isSuperAdmin() && !payload.fullName) {
      this.formError.set('Họ và tên không được để trống.');
      return;
    }

    this.submitting.set(true);
    this.formError.set('');
    this.adminApi
      .updateUser(target.id, payload)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (updated) => {
          this.submitting.set(false);
          this.editingUser.set(null);
          this.users.update((list) =>
            list.map((u) => (u.id === updated.id ? { ...updated, lockReason: u.lockReason } : u)),
          );
          this.toast.show('Đã cập nhật tài khoản thành công.', 'success');
        },
        error: (err) => {
          this.submitting.set(false);
          this.formError.set(extractApiError(err, 'Không thể cập nhật người dùng.'));
        },
      });
  }

  protected submitLockToggle(): void {
    const target = this.lockTarget();
    const reason = this.lockReason.trim();
    if (!target) return;

    const nextStatus = target.status === 'ACTIVE' ? 'LOCKED' : 'ACTIVE';
    if (nextStatus === 'LOCKED' && !reason) {
      this.formError.set('Vui lòng nhập lý do khóa tài khoản.');
      return;
    }

    this.submitting.set(true);
    this.formError.set('');
    this.adminApi
      .updateUserStatus(target.id, { status: nextStatus, reason: reason || null })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (updated) => {
          this.submitting.set(false);
          this.lockTarget.set(null);
          this.users.update((list) => list.map((u) => (u.id === updated.id ? updated : u)));
          this.toast.show(
            nextStatus === 'LOCKED'
              ? `Đã khóa tài khoản ${updated.fullName}.`
              : `Đã mở khóa tài khoản ${updated.fullName}.`,
            nextStatus === 'LOCKED' ? 'warning' : 'success',
          );
        },
        error: (err) => {
          this.submitting.set(false);
          this.formError.set(extractApiError(err, 'Không thể thay đổi trạng thái tài khoản.'));
        },
      });
  }

  protected submitApproval(): void {
    const target = this.approvalTarget();
    if (!target || target.status !== 'PENDING_EMAIL') return;

    this.submitting.set(true);
    this.formError.set('');
    this.adminApi
      .updateUserStatus(target.id, { status: 'ACTIVE' })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (approved) => {
          this.submitting.set(false);
          this.approvalTarget.set(null);
          this.users.update((list) => list.map((user) => (user.id === approved.id ? approved : user)));
          this.toast.show(`Đã duyệt tài khoản ${approved.fullName}.`, 'success');
        },
        error: (err) => {
          this.submitting.set(false);
          this.formError.set(extractApiError(err, 'Không thể duyệt tài khoản.'));
        },
      });
  }

  protected confirmDeleteUser(): void {
    const target = this.deleteTarget();
    if (!target) return;

    this.submitting.set(true);
    this.formError.set('');
    this.adminApi
      .deleteUser(target.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.submitting.set(false);
          this.deleteTarget.set(null);
          this.toast.show(`Đã xóa tài khoản ${target.fullName}.`, 'info');
          this.loadUsers(this.page());
        },
        error: (err) => {
          this.submitting.set(false);
          this.formError.set(extractApiError(err, 'Không thể xóa tài khoản.'));
        },
      });
  }
}

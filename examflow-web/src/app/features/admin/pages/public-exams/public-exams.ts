import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { AdminPaginationBar } from '../../components/admin-pagination/admin-pagination';
import { AdminPagination, AdminPublicExam, extractApiError } from '../../models/admin.model';
import { AdminApiService } from '../../services/admin-api';

@Component({
  selector: 'ef-admin-public-exams',
  standalone: true,
  imports: [FormsModule, EfIcon, AdminPaginationBar],
  host: {
    '(document:keydown.escape)': 'closeModal()',
  },
  templateUrl: './public-exams.html',
  styleUrl: './public-exams.css',
})
export class AdminPublicExamsPage implements OnInit {
  private readonly adminApi = inject(AdminApiService);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly exams = signal<AdminPublicExam[]>([]);
  protected readonly pagination = signal<AdminPagination | null>(null);
  protected readonly loading = signal(true);
  protected readonly loadError = signal('');
  protected readonly submitting = signal(false);

  protected readonly query = signal('');
  protected readonly statusFilter = signal<'' | 'VISIBLE' | 'HIDDEN'>('');
  protected readonly page = signal(1);

  protected readonly moderatingExam = signal<AdminPublicExam | null>(null);
  protected readonly targetHideState = signal(true);
  protected readonly formError = signal('');
  protected moderationReason = '';

  ngOnInit(): void {
    this.loadExams();
  }

  protected loadExams(targetPage = this.page()): void {
    this.page.set(targetPage);
    this.loading.set(true);
    this.loadError.set('');

    const status = this.statusFilter();
    this.adminApi
      .getModerationExams({
        q: this.query().trim() || undefined,
        isModeratedHidden: status === '' ? undefined : status === 'HIDDEN',
        page: targetPage,
        pageSize: 20,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.exams.set(res.items);
          this.pagination.set(res.pagination);
          this.loading.set(false);
        },
        error: (err) => {
          this.loading.set(false);
          this.loadError.set(extractApiError(err, 'Không thể tải danh sách đề công khai.'));
        },
      });
  }

  protected applyFilters(): void {
    this.loadExams(1);
  }

  protected resetFilters(): void {
    this.query.set('');
    this.statusFilter.set('');
    this.loadExams(1);
  }

  protected openModerateModal(exam: AdminPublicExam, hide: boolean): void {
    this.formError.set('');
    this.moderationReason = '';
    this.targetHideState.set(hide);
    this.moderatingExam.set(exam);
  }

  protected closeModal(): void {
    if (this.submitting()) return;
    this.moderatingExam.set(null);
    this.formError.set('');
  }

  protected confirmModeration(): void {
    const exam = this.moderatingExam();
    const hide = this.targetHideState();
    const reason = this.moderationReason.trim();
    if (!exam) return;

    if (hide && !reason) {
      this.formError.set('Vui lòng nhập lý do kiểm duyệt để gửi giảng viên và ghi Audit Log.');
      return;
    }

    this.submitting.set(true);
    this.formError.set('');
    this.adminApi
      .moderateExam(exam.id, {
        isModeratedHidden: hide,
        moderationReason: reason || null,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (updated) => {
          this.submitting.set(false);
          this.moderatingExam.set(null);
          this.exams.update((list) => list.map((item) => (item.id === updated.id ? updated : item)));
          this.toast.show(
            hide
              ? 'Đã ẩn đề công khai, gửi thông báo cho giảng viên & ghi Audit Log.'
              : `Đã khôi phục hiển thị đề "${updated.title}", thông báo giảng viên & ghi Audit Log.`,
            hide ? 'info' : 'success',
          );
        },
        error: (err) => {
          this.submitting.set(false);
          this.formError.set(extractApiError(err, 'Không thể cập nhật trạng thái kiểm duyệt đề.'));
        },
      });
  }
}

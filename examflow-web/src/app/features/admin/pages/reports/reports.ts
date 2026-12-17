import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { AdminPaginationBar } from '../../components/admin-pagination/admin-pagination';
import {
  AdminErrorReport,
  AdminPagination,
  AdminReportExamReview,
  AdminReportStatus,
  extractApiError,
} from '../../models/admin.model';
import { AdminApiService } from '../../services/admin-api';

@Component({
  selector: 'ef-admin-reports',
  standalone: true,
  imports: [FormsModule, EfIcon, AdminPaginationBar],
  host: {
    '(document:keydown.escape)': 'closeModal()',
  },
  templateUrl: './reports.html',
  styleUrl: './reports.css',
})
export class AdminReportsPage implements OnInit {
  private readonly adminApi = inject(AdminApiService);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly reports = signal<AdminErrorReport[]>([]);
  protected readonly pagination = signal<AdminPagination | null>(null);
  protected readonly loading = signal(true);
  protected readonly loadError = signal('');
  protected readonly submitting = signal(false);
  protected readonly moderationSubmitting = signal(false);

  protected readonly query = signal('');
  protected readonly statusFilter = signal<'' | AdminReportStatus>('');
  protected readonly categoryFilter = signal('');
  protected readonly page = signal(1);

  protected readonly activeReport = signal<AdminErrorReport | null>(null);
  protected readonly reportExam = signal<AdminReportExamReview | null>(null);
  protected readonly examLoading = signal(false);
  protected readonly examLoadError = signal('');
  protected readonly formError = signal('');
  protected readonly moderationError = signal('');
  protected readonly reportModerationTarget = signal<boolean | null>(null);
  protected moderationReason = '';
  protected resolveForm = {
    status: 'RESOLVED' as Exclude<AdminReportStatus, 'PENDING'>,
    handlerNote: '',
  };
  private examRequestVersion = 0;

  ngOnInit(): void {
    this.loadReports();
  }

  protected loadReports(targetPage = this.page()): void {
    this.page.set(targetPage);
    this.loading.set(true);
    this.loadError.set('');

    this.adminApi
      .getErrorReports({
        q: this.query().trim() || undefined,
        status: this.statusFilter() || undefined,
        category: this.categoryFilter() || undefined,
        page: targetPage,
        pageSize: 20,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.reports.set(res.items);
          this.pagination.set(res.pagination);
          this.loading.set(false);
        },
        error: (err) => {
          this.loading.set(false);
          this.loadError.set(extractApiError(err, 'Không thể tải danh sách báo cáo hệ thống.'));
        },
      });
  }

  protected applyFilters(): void {
    this.loadReports(1);
  }

  protected resetFilters(): void {
    this.query.set('');
    this.statusFilter.set('');
    this.categoryFilter.set('');
    this.loadReports(1);
  }

  protected categoryLabel(category: string): string {
    switch (category) {
      case 'POLICY_VIOLATION':
        return 'Vi phạm quy định';
      case 'SYSTEM_BUG':
        return 'Lỗi hệ thống';
      case 'DISPLAY_ERROR':
        return 'Lỗi hiển thị';
      case 'MISSING_DATA':
        return 'Thiếu dữ liệu';
      case 'WRONG_ANSWER':
        return 'Sai đáp án';
      default:
        return category;
    }
  }

  protected categoryBadgeClass(category: string): string {
    if (category === 'POLICY_VIOLATION') return 'badge-rose';
    if (category === 'SYSTEM_BUG') return 'badge-sky';
    return 'badge-amber';
  }

  protected statusLabel(status: AdminReportStatus): string {
    if (status === 'RESOLVED') return 'Đã xử lý';
    if (status === 'DISMISSED') return 'Đã từ chối';
    return 'Chờ xử lý';
  }

  protected statusBadgeClass(status: AdminReportStatus): string {
    if (status === 'RESOLVED') return 'badge-emerald';
    if (status === 'DISMISSED') return 'badge-grey';
    return 'badge-amber';
  }

  protected formatDateTime(iso: string): string {
    const d = new Date(iso);
    return Number.isNaN(d.getTime()) ? iso : d.toLocaleString('vi-VN');
  }

  protected openResolveModal(report: AdminErrorReport): void {
    this.examRequestVersion += 1;
    this.formError.set('');
    this.reportExam.set(null);
    this.examLoadError.set('');
    this.resolveForm = {
      status: report.status === 'DISMISSED' ? 'DISMISSED' : 'RESOLVED',
      handlerNote: report.handlerNote ?? '',
    };
    this.activeReport.set(report);
    if (report.examId !== null) {
      this.loadReportExam(report);
    }
  }

  protected retryLoadExam(): void {
    const report = this.activeReport();
    if (report?.examId !== null && report?.examId !== undefined) {
      this.loadReportExam(report);
    }
  }

  private loadReportExam(report: AdminErrorReport): void {
    const requestVersion = ++this.examRequestVersion;
    this.examLoading.set(true);
    this.examLoadError.set('');

    this.adminApi
      .getReportExamReview(report.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (exam) => {
          if (requestVersion !== this.examRequestVersion) return;
          this.reportExam.set(exam);
          this.examLoading.set(false);
        },
        error: (err) => {
          if (requestVersion !== this.examRequestVersion) return;
          this.examLoadError.set(extractApiError(err, 'Không thể tải nội dung đề được báo cáo.'));
          this.examLoading.set(false);
        },
      });
  }

  protected closeModal(): void {
    if (this.submitting() || this.moderationSubmitting()) return;
    this.examRequestVersion += 1;
    this.activeReport.set(null);
    this.reportExam.set(null);
    this.examLoading.set(false);
    this.examLoadError.set('');
    this.formError.set('');
    this.moderationError.set('');
    this.reportModerationTarget.set(null);
  }

  protected openReportModeration(hide: boolean): void {
    this.moderationError.set('');
    this.moderationReason = '';
    this.reportModerationTarget.set(hide);
  }

  protected cancelReportModeration(): void {
    if (this.moderationSubmitting()) return;
    this.reportModerationTarget.set(null);
    this.moderationError.set('');
  }

  protected confirmReportModeration(): void {
    const exam = this.reportExam();
    const hide = this.reportModerationTarget();
    const reason = this.moderationReason.trim();
    if (!exam || hide === null) return;
    if (exam.visibility !== 'PUBLIC') {
      this.moderationError.set('Chỉ đề công khai mới có thể ẩn hoặc khôi phục bằng chức năng kiểm duyệt.');
      return;
    }
    if (hide && !reason) {
      this.moderationError.set('Vui lòng nhập lý do kiểm duyệt khi ẩn đề.');
      return;
    }

    this.moderationSubmitting.set(true);
    this.moderationError.set('');
    this.adminApi
      .moderateExam(exam.id, { isModeratedHidden: hide, moderationReason: reason || null })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (updated) => {
          this.moderationSubmitting.set(false);
          this.reportExam.update((current) => current ? {
            ...current,
            isModeratedHidden: updated.isModeratedHidden,
            moderationReason: updated.moderationReason,
          } : current);
          this.reportModerationTarget.set(null);
          this.toast.show(
            hide
              ? 'Đã ẩn đề công khai, gửi thông báo cho giảng viên và ghi Audit Log.'
              : 'Đã khôi phục hiển thị đề, gửi thông báo cho giảng viên và ghi Audit Log.',
            hide ? 'info' : 'success',
          );
        },
        error: (err) => {
          this.moderationSubmitting.set(false);
          this.moderationError.set(extractApiError(err, 'Không thể cập nhật trạng thái kiểm duyệt đề.'));
        },
      });
  }

  protected submitResolution(): void {
    const report = this.activeReport();
    const handlerNote = this.resolveForm.handlerNote.trim();
    if (!report) return;
    if (report.examId !== null && !this.reportExam()) {
      this.formError.set('Cần tải được đề đính kèm để kiểm tra trước khi xử lý báo cáo.');
      return;
    }
    if (!handlerNote) {
      this.formError.set('Vui lòng nhập ghi chú xử lý trước khi lưu.');
      return;
    }

    this.submitting.set(true);
    this.formError.set('');
    this.adminApi
      .resolveErrorReport(report.id, {
        status: this.resolveForm.status,
        handlerNote,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (updated) => {
          this.submitting.set(false);
          this.activeReport.set(null);
          this.reports.update((list) => list.map((item) => (item.id === updated.id ? updated : item)));
          this.toast.show('Đã xử lý báo cáo, gửi phản hồi & ghi Audit Log.', 'success');
        },
        error: (err) => {
          this.submitting.set(false);
          this.formError.set(extractApiError(err, 'Không thể lưu kết quả xử lý báo cáo.'));
        },
      });
  }
}

import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { extractApiError } from '@shared/utils/http-error';
import { LecturerErrorReport } from '../../models/lecturer-workspace.model';
import { LecturerWorkspaceApiService } from '../../services/lecturer-workspace-api';

@Component({
  selector: 'ef-lecturer-error-reports',
  standalone: true,
  imports: [RouterLink, FormsModule, EfIcon],
  templateUrl: './error-reports.html',
  styleUrl: './error-reports.css',
})
export class LecturerErrorReportsPage implements OnInit {
  private readonly api = inject(LecturerWorkspaceApiService);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly reports = signal<LecturerErrorReport[]>([]);
  protected readonly activeReport = signal<LecturerErrorReport | null>(null);
  protected readonly resolveStatus = signal<'RESOLVED' | 'DISMISSED'>('RESOLVED');
  protected readonly resolveNote = signal('');

  protected readonly pageSize = 10;
  protected readonly currentPage = signal(1);
  protected readonly totalPages = computed(() => Math.max(1, Math.ceil(this.reports().length / this.pageSize)));
  protected readonly pagedReports = computed(() => {
    const page = Math.min(this.currentPage(), this.totalPages());
    const start = (page - 1) * this.pageSize;
    return this.reports().slice(start, start + this.pageSize);
  });

  ngOnInit(): void {
    this.loadReports();
  }

  protected statusLabel(status: LecturerErrorReport['status']): string {
    if (status === 'RESOLVED') return 'Đã xử lý';
    if (status === 'DISMISSED') return 'Đã từ chối';
    return 'Chờ xử lý';
  }

  protected categoryLabel(category: string): string {
    if (category === 'WRONG_ANSWER') return 'Sai đáp án';
    if (category === 'DISPLAY_ERROR') return 'Lỗi hiển thị';
    if (category === 'MISSING_DATA') return 'Thiếu dữ kiện';
    if (category === 'POLICY_VIOLATION') return 'Vi phạm quy định';
    if (category === 'SYSTEM_BUG') return 'Lỗi hệ thống';
    return category;
  }

  protected openResolveModal(report: LecturerErrorReport): void {
    this.activeReport.set(report);
    this.resolveStatus.set(report.status === 'DISMISSED' ? 'DISMISSED' : 'RESOLVED');
    this.resolveNote.set(report.handlerNote ?? '');
  }

  protected confirmResolve(): void {
    const target = this.activeReport();
    if (!target) return;

    this.api
      .handleErrorReport(target.id, this.resolveStatus(), this.resolveNote().trim())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.activeReport.set(null);
          this.loadReports();
          window.dispatchEvent(new Event('ef:reports-changed'));
          this.toast.show('Đã cập nhật báo cáo & gửi thông báo tới Học sinh.', 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.toast.show(extractApiError(err, 'Không thể xử lý báo cáo lỗi.'), 'danger');
        },
      });
  }

  protected goToPage(page: number): void {
    const clamped = Math.max(1, Math.min(page, this.totalPages()));
    this.currentPage.set(clamped);
  }

  private loadReports(): void {
    this.api
      .getErrorReports()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (list) => {
          this.reports.set(list);
          if (this.currentPage() > this.totalPages()) {
            this.currentPage.set(this.totalPages());
          }
        },
      });
  }
}

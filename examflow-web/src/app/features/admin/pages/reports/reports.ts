import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { AdminReport, AdminReportStatus, INITIAL_ADMIN_REPORTS } from '../../models/admin.mock';

@Component({
  selector: 'ef-admin-reports',
  standalone: true,
  imports: [FormsModule, RouterLink, EfIcon],
  host: {
    '(document:keydown.escape)': 'closeModal()',
  },
  templateUrl: './reports.html',
  styleUrl: './reports.css',
})
export class AdminReportsPage {
  private readonly toast = inject(ToastService);

  protected readonly reports = signal<AdminReport[]>(INITIAL_ADMIN_REPORTS);
  protected readonly query = signal('');
  protected readonly statusFilter = signal<'' | AdminReportStatus>('');

  protected readonly activeReport = signal<AdminReport | null>(null);
  protected readonly formError = signal('');
  protected resolveForm = {
    status: 'RESOLVED' as Exclude<AdminReportStatus, 'PENDING'>,
    note: '',
  };

  protected readonly filteredReports = computed(() => {
    const q = this.query().trim().toLowerCase();
    const status = this.statusFilter();
    return this.reports().filter((r) => {
      const matchQuery =
        !q ||
        r.targetLabel.toLowerCase().includes(q) ||
        r.description.toLowerCase().includes(q) ||
        r.categoryLabel.toLowerCase().includes(q);
      const matchStatus = !status || r.status === status;
      return matchQuery && matchStatus;
    });
  });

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

  protected openResolveModal(report: AdminReport): void {
    this.formError.set('');
    this.resolveForm = {
      status: report.status === 'DISMISSED' ? 'DISMISSED' : 'RESOLVED',
      note: report.resolutionNote ?? 'Đã kiểm tra và ẩn bài kiểm tra vi phạm.',
    };
    this.activeReport.set(report);
  }

  protected closeModal(): void {
    this.activeReport.set(null);
    this.formError.set('');
  }

  protected submitResolution(): void {
    const report = this.activeReport();
    const note = this.resolveForm.note.trim();
    if (!report) return;
    if (!note) {
      this.formError.set('Vui lòng nhập ghi chú xử lý trước khi lưu.');
      return;
    }
    this.reports.update((list) =>
      list.map((item) =>
        item.id === report.id
          ? { ...item, status: this.resolveForm.status, resolutionNote: note }
          : item,
      ),
    );
    this.closeModal();
    this.toast.show('Đã xử lý báo cáo & ghi Audit Log.', 'success');
  }
}

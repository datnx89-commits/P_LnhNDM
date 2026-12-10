import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { ErrorReportItem, MOCK_ERROR_REPORTS } from '../../models/lecturer.mock';

@Component({
  selector: 'ef-lecturer-error-reports',
  standalone: true,
  imports: [RouterLink, FormsModule, EfIcon],
  templateUrl: './error-reports.html',
  styleUrl: './error-reports.css',
})
export class LecturerErrorReportsPage {
  private readonly toast = inject(ToastService);

  protected readonly reports = signal<ErrorReportItem[]>([...MOCK_ERROR_REPORTS]);
  protected readonly activeReport = signal<ErrorReportItem | null>(null);
  protected readonly resolveStatus = signal<'RESOLVED' | 'DISMISSED'>('RESOLVED');
  protected readonly resolveNote = signal(
    'Đã bổ sung điều kiện m != 0 và cập nhật lại đề. Cảm ơn em đã báo lỗi.',
  );

  protected statusLabel(status: ErrorReportItem['status']): string {
    if (status === 'RESOLVED') return 'Đã xử lý';
    if (status === 'DISMISSED') return 'Đã từ chối';
    return 'Chờ xử lý';
  }

  protected openResolveModal(report: ErrorReportItem): void {
    this.activeReport.set(report);
    this.resolveStatus.set(report.status === 'DISMISSED' ? 'DISMISSED' : 'RESOLVED');
    this.resolveNote.set(
      report.responseNote ?? 'Đã rà soát và cập nhật lại nội dung câu hỏi. Cảm ơn em đã báo lỗi.',
    );
  }

  protected confirmResolve(): void {
    const target = this.activeReport();
    if (!target) return;
    this.reports.update((list) =>
      list.map((r) =>
        r.id === target.id
          ? { ...r, status: this.resolveStatus(), responseNote: this.resolveNote().trim() }
          : r,
      ),
    );
    this.activeReport.set(null);
    this.toast.show('Đã cập nhật báo cáo & gửi thông báo tới Sinh viên.', 'success');
  }
}

import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { AdminPaginationBar } from '../../components/admin-pagination/admin-pagination';
import { AdminAuditLog, AdminPagination, extractApiError } from '../../models/admin.model';
import { AdminApiService } from '../../services/admin-api';

@Component({
  selector: 'ef-admin-audit-logs',
  standalone: true,
  imports: [FormsModule, EfIcon, AdminPaginationBar],
  host: {
    '(document:keydown.escape)': 'selectedLog.set(null)',
  },
  templateUrl: './audit-logs.html',
  styleUrl: './audit-logs.css',
})
export class AdminAuditLogsPage implements OnInit {
  private readonly adminApi = inject(AdminApiService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly logs = signal<AdminAuditLog[]>([]);
  protected readonly pagination = signal<AdminPagination | null>(null);
  protected readonly loading = signal(true);
  protected readonly loadError = signal('');

  protected readonly query = signal('');
  protected readonly actionFilter = signal('');
  protected readonly targetTypeFilter = signal('');
  protected readonly fromDate = signal('');
  protected readonly toDate = signal('');
  protected readonly page = signal(1);

  protected readonly actionOptions = signal<string[]>([]);
  protected readonly targetTypeOptions = signal<string[]>([]);
  protected readonly selectedLog = signal<AdminAuditLog | null>(null);

  ngOnInit(): void {
    this.loadLogs();
  }

  protected loadLogs(targetPage = this.page()): void {
    this.page.set(targetPage);
    this.loading.set(true);
    this.loadError.set('');

    const fromIso = this.fromDate() ? `${this.fromDate()}T00:00:00Z` : undefined;
    const toIso = this.toDate() ? `${this.toDate()}T23:59:59.999Z` : undefined;

    this.adminApi
      .getAuditLogs({
        q: this.query().trim() || undefined,
        action: this.actionFilter() || undefined,
        targetType: this.targetTypeFilter() || undefined,
        from: fromIso,
        to: toIso,
        page: targetPage,
        pageSize: 20,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.logs.set(res.items);
          this.pagination.set(res.pagination);
          if (res.meta) {
            this.actionOptions.set(res.meta.actions ?? []);
            this.targetTypeOptions.set(res.meta.targetTypes ?? []);
          }
          this.loading.set(false);
        },
        error: (err) => {
          this.loading.set(false);
          this.loadError.set(extractApiError(err, 'Không thể tải nhật ký hoạt động.'));
        },
      });
  }

  protected applyFilters(): void {
    this.loadLogs(1);
  }

  protected resetFilters(): void {
    this.query.set('');
    this.actionFilter.set('');
    this.targetTypeFilter.set('');
    this.fromDate.set('');
    this.toDate.set('');
    this.loadLogs(1);
  }

  protected hasFilters(): boolean {
    return Boolean(
      this.query().trim() ||
        this.actionFilter() ||
        this.targetTypeFilter() ||
        this.fromDate() ||
        this.toDate(),
    );
  }

  protected formatDateTime(iso: string): string {
    const d = new Date(iso);
    return Number.isNaN(d.getTime()) ? iso : d.toLocaleString('vi-VN');
  }

  protected formatDetails(detailsJson: string | null): string {
    if (!detailsJson) return '{}';
    try {
      return JSON.stringify(JSON.parse(detailsJson), null, 2);
    } catch {
      return detailsJson;
    }
  }
}

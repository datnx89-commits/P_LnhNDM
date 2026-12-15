import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { AdminPaginationBar } from '../../components/admin-pagination/admin-pagination';
import { AdminAuditLog, AdminPagination, extractApiError } from '../../models/admin.model';
import { AdminApiService } from '../../services/admin-api';

interface AuditDiffRow {
  key: string;
  label: string;
  before: string;
  after: string;
  changed: boolean;
}

interface ParsedAuditDetails {
  rows: AuditDiffRow[];
  reason: string | null;
  rawPretty: string;
}

const FIELD_LABELS: Record<string, string> = {
  Email: 'Email',
  email: 'Email',
  FullName: 'Họ và tên',
  fullName: 'Họ và tên',
  Phone: 'Số điện thoại',
  phone: 'Số điện thoại',
  Role: 'Vai trò',
  role: 'Vai trò',
  Status: 'Trạng thái',
  status: 'Trạng thái',
  TokenVersion: 'Phiên bản Token',
  tokenVersion: 'Phiên bản Token',
  Code: 'Mã danh mục',
  code: 'Mã danh mục',
  Name: 'Tên danh mục',
  name: 'Tên danh mục',
  SortOrder: 'Thứ tự hiển thị',
  sortOrder: 'Thứ tự hiển thị',
  IsHidden: 'Trạng thái ẩn',
  isHidden: 'Trạng thái ẩn',
  is_hidden: 'Trạng thái ẩn',
  CategoryType: 'Loại danh mục',
  IsModeratedHidden: 'Ẩn kiểm duyệt',
  isModeratedHidden: 'Ẩn kiểm duyệt',
  is_moderated_hidden: 'Ẩn kiểm duyệt',
  ModerationReason: 'Lý do kiểm duyệt',
  moderationReason: 'Lý do kiểm duyệt',
  moderation_reason: 'Lý do kiểm duyệt',
  HandlerNote: 'Ghi chú xử lý',
  handlerNote: 'Ghi chú xử lý',
  Id: 'Mã bản ghi',
};

@Component({
  selector: 'ef-admin-audit-logs',
  standalone: true,
  imports: [FormsModule, EfIcon, AdminPaginationBar],
  host: {
    '(document:keydown.escape)': 'closeDetail()',
  },
  templateUrl: './audit-logs.html',
  styleUrl: './audit-logs.css',
})
export class AdminAuditLogsPage implements OnInit {
  private readonly adminApi = inject(AdminApiService);
  private readonly toast = inject(ToastService);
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
  protected readonly detailTab = signal<'diff' | 'raw'>('diff');

  protected readonly parsedDetails = computed<ParsedAuditDetails | null>(() => {
    const log = this.selectedLog();
    if (!log) return null;
    return this.parseDetails(log.detailsJson);
  });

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

  protected openDetail(log: AdminAuditLog): void {
    this.detailTab.set('diff');
    this.selectedLog.set(log);
  }

  protected closeDetail(): void {
    this.selectedLog.set(null);
  }

  protected copyRawJson(): void {
    const raw = this.parsedDetails()?.rawPretty;
    if (!raw || !navigator.clipboard) return;
    navigator.clipboard
      .writeText(raw)
      .then(() => this.toast.show('Đã sao chép dữ liệu JSON.', 'info'))
      .catch(() => this.toast.show('Không thể sao chép vào clipboard.', 'warning'));
  }

  protected formatDateTime(iso: string): string {
    const d = new Date(iso);
    return Number.isNaN(d.getTime()) ? iso : d.toLocaleString('vi-VN');
  }

  private parseDetails(detailsJson: string | null): ParsedAuditDetails {
    if (!detailsJson) {
      return { rows: [], reason: null, rawPretty: '{}' };
    }

    try {
      const parsed = JSON.parse(detailsJson) as Record<string, unknown>;
      const rawPretty = JSON.stringify(parsed, null, 2);

      const beforeObj = this.asRecord(parsed['before']);
      const afterObj = this.asRecord(parsed['after']);
      const reasonVal = parsed['reason'];
      const reason = typeof reasonVal === 'string' && reasonVal.trim() ? reasonVal.trim() : null;

      const rows: AuditDiffRow[] = [];
      if (beforeObj || afterObj) {
        const keys = new Set<string>([
          ...Object.keys(beforeObj ?? {}),
          ...Object.keys(afterObj ?? {}),
        ]);
        for (const key of keys) {
          const beforeStr = this.formatValue(beforeObj?.[key]);
          const afterStr = this.formatValue(afterObj?.[key]);
          rows.push({
            key,
            label: FIELD_LABELS[key] ?? key,
            before: beforeStr,
            after: afterStr,
            changed: Boolean(beforeObj && afterObj && beforeStr !== afterStr),
          });
        }
      } else {
        for (const [key, value] of Object.entries(parsed)) {
          if (key === 'reason') continue;
          rows.push({
            key,
            label: FIELD_LABELS[key] ?? key,
            before: '—',
            after: this.formatValue(value),
            changed: false,
          });
        }
      }

      return { rows, reason, rawPretty };
    } catch {
      return { rows: [], reason: null, rawPretty: detailsJson };
    }
  }

  private asRecord(value: unknown): Record<string, unknown> | null {
    if (value && typeof value === 'object' && !Array.isArray(value)) {
      return value as Record<string, unknown>;
    }
    return null;
  }

  private formatValue(value: unknown): string {
    if (value === undefined || value === null || value === '') return '—';
    if (typeof value === 'boolean') return value ? 'Có' : 'Không';
    if (typeof value === 'object') return JSON.stringify(value);
    return String(value);
  }
}

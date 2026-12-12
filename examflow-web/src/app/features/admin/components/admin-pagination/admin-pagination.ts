import { Component, input, output } from '@angular/core';
import { AdminPagination } from '../../models/admin.model';

@Component({
  selector: 'ef-admin-pagination',
  standalone: true,
  template: `
    @if (pagination(); as p) {
      @if (p.totalItems > 0) {
        <div class="flex justify-between items-center flex-wrap gap-sm" style="margin-top: 14px; padding-top: 12px; border-top: 1px solid var(--color-border, #e5e7eb);">
          <div class="type-body-sm">
            Trang <strong>{{ p.page }}</strong> / {{ p.totalPages || 1 }} · Tổng <strong>{{ p.totalItems }}</strong> bản ghi
          </div>
          <div class="flex gap-xs">
            <button
              type="button"
              class="btn btn-secondary btn-xs"
              [disabled]="disabled() || p.page <= 1"
              (click)="pageChange.emit(p.page - 1)">
              ← Trước
            </button>
            <button
              type="button"
              class="btn btn-secondary btn-xs"
              [disabled]="disabled() || p.page >= p.totalPages"
              (click)="pageChange.emit(p.page + 1)">
              Sau →
            </button>
          </div>
        </div>
      }
    }
  `,
})
export class AdminPaginationBar {
  readonly pagination = input<AdminPagination | null>(null);
  readonly disabled = input(false);
  readonly pageChange = output<number>();
}

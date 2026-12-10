import { Component, computed, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { AdminAuditLog, INITIAL_ADMIN_AUDIT_LOGS } from '../../models/admin.mock';

@Component({
  selector: 'ef-admin-audit-logs',
  standalone: true,
  imports: [FormsModule, EfIcon],
  host: {
    '(document:keydown.escape)': 'selectedLog.set(null)',
  },
  templateUrl: './audit-logs.html',
  styleUrl: './audit-logs.css',
})
export class AdminAuditLogsPage {
  protected readonly logs = signal<AdminAuditLog[]>(INITIAL_ADMIN_AUDIT_LOGS);
  protected readonly query = signal('');
  protected readonly actionFilter = signal('');
  protected readonly selectedLog = signal<AdminAuditLog | null>(null);

  protected readonly actionOptions = computed(() =>
    Array.from(new Set(this.logs().map((l) => l.action))),
  );

  protected readonly filteredLogs = computed(() => {
    const q = this.query().trim().toLowerCase();
    const action = this.actionFilter();
    return this.logs().filter((l) => {
      const matchQuery =
        !q ||
        l.actorName.toLowerCase().includes(q) ||
        l.target.toLowerCase().includes(q) ||
        l.ip.toLowerCase().includes(q) ||
        l.action.toLowerCase().includes(q);
      const matchAction = !action || l.action === action;
      return matchQuery && matchAction;
    });
  });

  protected resetFilters(): void {
    this.query.set('');
    this.actionFilter.set('');
  }

  protected formatDetails(details: Record<string, unknown>): string {
    return JSON.stringify(details, null, 2);
  }
}

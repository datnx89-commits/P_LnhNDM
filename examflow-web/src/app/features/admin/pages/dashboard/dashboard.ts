import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { AdminDashboard, extractApiError } from '../../models/admin.model';
import { AdminApiService } from '../../services/admin-api';

const BAR_COLORS = ['var(--color-ink)', 'var(--color-sky)', 'var(--color-ink)', 'var(--color-sky)'];

@Component({
  selector: 'ef-admin-dashboard',
  standalone: true,
  imports: [RouterLink, EfIcon],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css',
})
export class AdminDashboardPage implements OnInit {
  private readonly adminApi = inject(AdminApiService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly loading = signal(true);
  protected readonly loadError = signal('');
  protected readonly data = signal<AdminDashboard | null>(null);

  protected readonly distribution = computed(() => {
    const items = this.data()?.subjectDistribution ?? [];
    const maxCount = Math.max(1, ...items.map((i) => i.examCount));
    return items.map((item, idx) => ({
      ...item,
      percent: Math.round((item.examCount / maxCount) * 100),
      barColor: BAR_COLORS[idx % BAR_COLORS.length],
    }));
  });

  ngOnInit(): void {
    this.loadDashboard();
  }

  protected loadDashboard(): void {
    this.loading.set(true);
    this.loadError.set('');
    this.adminApi
      .getDashboard()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.data.set(res);
          this.loading.set(false);
        },
        error: (err) => {
          this.loading.set(false);
          this.loadError.set(extractApiError(err, 'Không thể tải dữ liệu tổng quan hệ thống.'));
        },
      });
  }

  protected formatDateTime(iso: string): string {
    const d = new Date(iso);
    return Number.isNaN(d.getTime()) ? iso : d.toLocaleString('vi-VN');
  }
}

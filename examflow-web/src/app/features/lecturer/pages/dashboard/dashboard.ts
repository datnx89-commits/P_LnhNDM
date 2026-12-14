import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import {
  PendingErrorReportSummary,
  RecentExamItem,
  SubjectDistributionItem,
} from '../../models/lecturer-dashboard.model';
import { LecturerDashboardApiService } from '../../services/lecturer-dashboard-api';

@Component({
  selector: 'ef-lecturer-dashboard',
  standalone: true,
  imports: [RouterLink, EfIcon],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css',
})
export class LecturerDashboardPage implements OnInit {
  private readonly dashboardApi = inject(LecturerDashboardApiService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly loading = signal(false);
  protected readonly totalFolders = signal(0);
  protected readonly totalExams = signal(0);
  protected readonly publicExams = signal(0);
  protected readonly pendingReportsCount = signal(0);
  protected readonly subjectDistribution = signal<SubjectDistributionItem[]>([]);
  protected readonly openReports = signal<PendingErrorReportSummary[]>([]);
  protected readonly recentExams = signal<RecentExamItem[]>([]);

  ngOnInit(): void {
    this.loading.set(true);
    this.dashboardApi
      .getDashboard()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (data) => {
          this.loading.set(false);
          this.totalFolders.set(data.totalFolders);
          this.totalExams.set(data.totalExams);
          this.publicExams.set(data.publicExams);
          this.pendingReportsCount.set(data.pendingReportsCount);
          this.subjectDistribution.set(data.subjectDistribution);
          this.openReports.set(data.pendingReports);
          this.recentExams.set(
            data.recentExams.map((e) => ({
              ...e,
              updatedAt: this.formatDate(e.updatedAt),
            })),
          );
        },
        error: () => {
          this.loading.set(false);
        },
      });
  }

  private formatDate(iso: string): string {
    const d = new Date(iso);
    return Number.isNaN(d.getTime()) ? iso : d.toLocaleDateString('vi-VN');
  }
}

import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { PublicExamStat, QuestionAnalytics } from '../../models/lecturer-workspace.model';
import { LecturerWorkspaceApiService } from '../../services/lecturer-workspace-api';

@Component({
  selector: 'ef-lecturer-public-stats',
  standalone: true,
  imports: [RouterLink, EfIcon],
  templateUrl: './public-stats.html',
  styleUrl: './public-stats.css',
})
export class LecturerPublicStatsPage implements OnInit {
  private readonly api = inject(LecturerWorkspaceApiService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly publicExams = signal<PublicExamStat[]>([]);
  protected readonly selectedExam = signal<PublicExamStat | null>(null);
  protected readonly analytics = signal<QuestionAnalytics[]>([]);
  protected readonly loadingAnalytics = signal(false);

  protected readonly pageSize = 10;
  protected readonly currentPage = signal(1);
  protected readonly totalPages = computed(() => Math.max(1, Math.ceil(this.publicExams().length / this.pageSize)));
  protected readonly pagedPublicExams = computed(() => {
    const page = Math.min(this.currentPage(), this.totalPages());
    const start = (page - 1) * this.pageSize;
    return this.publicExams().slice(start, start + this.pageSize);
  });

  protected readonly totalDownloads = computed(() =>
    this.publicExams().reduce((sum, e) => sum + e.pdfDownloadCount, 0),
  );
  protected readonly totalAttempts = computed(() =>
    this.publicExams().reduce((sum, e) => sum + e.onlineAttemptCount, 0),
  );
  protected readonly overallAvgScore = computed(() => {
    const list = this.publicExams();
    if (list.length === 0) return '0.0';
    return (list.reduce((sum, e) => sum + e.averageScore, 0) / list.length).toFixed(1);
  });

  ngOnInit(): void {
    this.api
      .getPublicStats()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (list) => {
          this.publicExams.set(list);
          this.currentPage.set(1);
        },
      });
  }

  protected goToPage(page: number): void {
    const clamped = Math.max(1, Math.min(page, this.totalPages()));
    this.currentPage.set(clamped);
  }

  protected openAnalytics(exam: PublicExamStat): void {
    this.selectedExam.set(exam);
    this.analytics.set([]);
    this.loadingAnalytics.set(true);

    this.api
      .getExamAnalytics(exam.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (rows) => {
          this.loadingAnalytics.set(false);
          this.analytics.set(rows);
        },
        error: () => {
          this.loadingAnalytics.set(false);
        },
      });
  }
}

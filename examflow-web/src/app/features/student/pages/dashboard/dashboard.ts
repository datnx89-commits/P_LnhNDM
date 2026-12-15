import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { AttemptSummary, Dashboard, StudentApi, SubjectStats } from '../../services/student-api';

@Component({
  selector: 'ef-student-dashboard', standalone: true,
  imports: [RouterLink, EfIcon],
  templateUrl: './dashboard.html', styleUrl: './dashboard.css',
})
export class StudentDashboardPage implements OnInit {
  private readonly api = inject(StudentApi);
  protected readonly dashboard = signal<Dashboard | null>(null);
  protected readonly subjectStats = signal<SubjectStats[]>([]);
  protected readonly publicExamsCount = signal(0);
  protected readonly bookmarksCount = signal(0);
  protected readonly error = signal('');
  protected readonly inProgress = signal<AttemptSummary[]>([]);

  ngOnInit(): void { void this.load(); }
  protected async load(): Promise<void> {
    this.error.set('');
    try {
      const [dashboard, stats, exams, bookmarks, inProgress] = await Promise.all([
        firstValueFrom(this.api.dashboard()),
        firstValueFrom(this.api.stats()),
        firstValueFrom(this.api.exams({ pageSize: 1 })),
        firstValueFrom(this.api.bookmarks()),
        firstValueFrom(this.api.inProgress()),
      ]);
      this.dashboard.set(dashboard);
      this.subjectStats.set(stats);
      this.publicExamsCount.set(exams.pagination.totalItems);
      this.bookmarksCount.set(bookmarks.pagination.totalItems);
      this.inProgress.set(inProgress);
    } catch { this.error.set('Không tải được tổng quan học tập.'); }
  }
}

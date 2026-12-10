import { Component, computed, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { MOCK_ERROR_REPORTS, MOCK_EXAMS, MOCK_FOLDERS } from '../../models/lecturer.mock';

@Component({
  selector: 'ef-lecturer-dashboard',
  standalone: true,
  imports: [RouterLink, EfIcon],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css',
})
export class LecturerDashboardPage {
  private readonly folders = signal(MOCK_FOLDERS);
  private readonly exams = signal(MOCK_EXAMS);
  private readonly reports = signal(MOCK_ERROR_REPORTS);

  protected readonly totalFolders = computed(() => this.folders().length);
  protected readonly totalExams = computed(() => this.exams().length);
  protected readonly publicExams = computed(
    () => this.exams().filter((e) => e.visibility === 'PUBLIC').length,
  );
  protected readonly openReports = computed(() =>
    this.reports().filter((r) => r.status === 'OPEN'),
  );
  protected readonly recentExams = computed(() => this.exams().slice(0, 4));

  protected readonly subjectDistribution = [
    { subject: 'Toán học', count: 6, pct: 100, color: 'var(--color-sky)' },
    { subject: 'Vật lý', count: 4, pct: 66, color: 'var(--color-ink)' },
    { subject: 'Tiếng Anh', count: 2, pct: 33, color: 'var(--color-sky)' },
  ];
}

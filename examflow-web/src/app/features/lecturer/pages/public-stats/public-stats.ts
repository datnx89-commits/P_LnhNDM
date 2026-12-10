import { Component, computed, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { LecturerExam, MOCK_EXAMS } from '../../models/lecturer.mock';

@Component({
  selector: 'ef-lecturer-public-stats',
  standalone: true,
  imports: [RouterLink, EfIcon],
  templateUrl: './public-stats.html',
  styleUrl: './public-stats.css',
})
export class LecturerPublicStatsPage {
  protected readonly publicExams = signal<LecturerExam[]>(
    MOCK_EXAMS.filter((e) => e.visibility === 'PUBLIC'),
  );
  protected readonly selectedExam = signal<LecturerExam | null>(null);

  protected readonly totalDownloads = computed(() =>
    this.publicExams().reduce((sum, e) => sum + e.pdfDownloads, 0),
  );
  protected readonly totalAttempts = computed(() =>
    this.publicExams().reduce((sum, e) => sum + e.onlineAttempts, 0),
  );
  protected readonly overallAvgScore = computed(() => {
    const list = this.publicExams();
    if (list.length === 0) return '0.0';
    return (list.reduce((sum, e) => sum + e.avgScore, 0) / list.length).toFixed(1);
  });
}

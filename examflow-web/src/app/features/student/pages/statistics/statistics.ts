import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AttemptSummary, StudentApi, SubjectStats } from '../../services/student-api';
import { downloadCsv } from '../../services/student-csv';

@Component({
  selector: 'ef-student-statistics', standalone: true,
  imports: [RouterLink, FormsModule],
  templateUrl: './statistics.html', styleUrl: './statistics.css',
})
export class StudentStatisticsPage implements OnInit {
  private readonly api = inject(StudentApi);
  protected readonly stats = signal<SubjectStats[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal('');
  protected from = '';
  protected to = '';
  protected readonly selectedSubject = signal<number | null>(null);
  protected readonly trend = signal<AttemptSummary[]>([]);
  protected readonly trendError = signal('');

  protected async selectSubject(id: number): Promise<void> {
    if (this.selectedSubject() === id) { this.selectedSubject.set(null); this.trend.set([]); return; }
    this.selectedSubject.set(id);
    this.trend.set([]);
    this.trendError.set('');
    try {
      const query = { subjectId: id, mode: 'ONLINE', from: this.from || undefined, to: this.to || undefined, pageSize: 100 };
      const rows: AttemptSummary[] = [];
      for (let page = 1; ; page++) {
        const result = await firstValueFrom(this.api.attempts({ ...query, page }));
        rows.push(...result.items.filter(a => a.status === 'SUBMITTED' && a.scorePercentage !== null));
        if (rows.length >= 20 || page >= result.pagination.totalPages) break;
      }
      this.trend.set(rows.slice(0, 20).reverse());
    } catch { this.trendError.set('Không tải được biến động điểm.'); }
  }

  protected applyFilter(): void {
    if (this.from && this.to && this.from > this.to) { this.error.set('Khoảng ngày không hợp lệ.'); return; }
    const subject = this.selectedSubject();
    this.selectedSubject.set(null);
    this.trend.set([]);
    void this.load();
    if (subject !== null) void this.selectSubject(subject);
  }
  protected exportCsv(): void {
    downloadCsv('student-statistics.csv',
      ['Subject', 'Attempts', 'Correct', 'Total', 'Correct rate', 'Average score'],
      this.stats().map(s => [s.subjectName, s.gradedAttempts, s.correctAnswers,
        s.totalQuestions, s.correctRate, s.averageScore]));
  }

  ngOnInit(): void { void this.load(); }
  protected async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try { this.stats.set(await firstValueFrom(this.api.stats({ from: this.from || undefined, to: this.to || undefined }))); }
    catch { this.error.set('Không tải được thống kê.'); }
    finally { this.loading.set(false); }
  }
}

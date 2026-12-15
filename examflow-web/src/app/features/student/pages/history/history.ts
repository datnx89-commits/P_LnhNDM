import { DatePipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AttemptSummary, StudentApi } from '../../services/student-api';
import { downloadCsv } from '../../services/student-csv';

@Component({
  selector: 'ef-student-history', standalone: true,
  imports: [DatePipe, RouterLink, FormsModule],
  templateUrl: './history.html', styleUrl: './history.css',
})
export class StudentHistoryPage implements OnInit {
  private readonly api = inject(StudentApi);
  protected readonly attempts = signal<AttemptSummary[]>([]);
  protected readonly modeFilter = signal<'ALL' | 'ONLINE' | 'OFFLINE_CHECK'>('ALL');
  protected readonly page = signal(1);
  protected readonly totalPages = signal(0);
  protected readonly totalItems = signal(0);
  protected readonly loading = signal(true);
  protected readonly error = signal('');
  protected search = '';
  protected from = '';
  protected to = '';
  protected readonly exporting = signal(false);
  protected readonly compareSelected = signal<AttemptSummary[]>([]);

  private query(page: number, pageSize = 20) {
    return { mode: this.modeFilter() === 'ALL' ? undefined : this.modeFilter(),
      q: this.search.trim(), from: this.from || undefined, to: this.to || undefined, page, pageSize };
  }
  protected applyFilter(): void {
    if (this.from && this.to && this.from > this.to) { this.error.set('Khoảng ngày không hợp lệ.'); return; }
    this.page.set(1); this.compareSelected.set([]); void this.load();
  }
  protected toggleCompare(attempt: AttemptSummary): void {
    this.compareSelected.update(rows => rows.some(a => a.attemptId === attempt.attemptId)
      ? rows.filter(a => a.attemptId !== attempt.attemptId)
      : rows.length < 2 ? [...rows, attempt] : [rows[1], attempt]);
  }
  protected async exportCsv(): Promise<void> {
    if (this.exporting()) return;
    this.exporting.set(true);
    try {
      const first = await firstValueFrom(this.api.attempts(this.query(1, 100)));
      const rows = [...first.items];
      for (let page = 2; page <= first.pagination.totalPages; page++) {
        rows.push(...(await firstValueFrom(this.api.attempts(this.query(page, 100)))).items);
      }
      downloadCsv('student-history.csv',
        ['Attempt ID', 'Exam', 'Mode', 'Status', 'Score', 'Started', 'Submitted'],
        rows.map(a => [a.attemptId, a.examTitle, a.attemptMode, a.status,
          a.scorePercentage, a.startedAt, a.submittedAt]));
    } catch { this.error.set('Không xuất được lịch sử.'); }
    finally { this.exporting.set(false); }
  }

  ngOnInit(): void { void this.load(); }
  protected changeMode(mode: 'ALL' | 'ONLINE' | 'OFFLINE_CHECK'): void {
    this.modeFilter.set(mode);
    this.compareSelected.set([]);
    this.page.set(1);
    void this.load();
  }
  protected changePage(page: number): void {
    if (page < 1 || page > this.totalPages()) return;
    this.page.set(page);
    void this.load();
  }
  protected async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const result = await firstValueFrom(this.api.attempts(this.query(this.page())));
      this.attempts.set(result.items);
      this.totalPages.set(result.pagination.totalPages);
      this.totalItems.set(result.pagination.totalItems);
    } catch { this.error.set('Không tải được lịch sử làm bài.'); }
    finally { this.loading.set(false); }
  }
}

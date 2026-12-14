import { DatePipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AttemptSummary, StudentApi } from '../../services/student-api';

@Component({
  selector: 'ef-student-history', standalone: true,
  imports: [DatePipe, RouterLink],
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

  ngOnInit(): void { void this.load(); }
  protected changeMode(mode: 'ALL' | 'ONLINE' | 'OFFLINE_CHECK'): void {
    this.modeFilter.set(mode);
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
      const mode = this.modeFilter() === 'ALL' ? undefined : this.modeFilter();
      const result = await firstValueFrom(this.api.attempts({ mode, page: this.page() }));
      this.attempts.set(result.items);
      this.totalPages.set(result.pagination.totalPages);
      this.totalItems.set(result.pagination.totalItems);
    } catch { this.error.set('Không tải được lịch sử làm bài.'); }
    finally { this.loading.set(false); }
  }
}

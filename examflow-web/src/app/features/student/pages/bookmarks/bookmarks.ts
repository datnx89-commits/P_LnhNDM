import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { ExamSummary, StudentApi } from '../../services/student-api';

@Component({
  selector: 'ef-student-bookmarks', standalone: true,
  imports: [RouterLink, EfIcon, FormsModule],
  templateUrl: './bookmarks.html', styleUrl: './bookmarks.css',
})
export class StudentBookmarksPage implements OnInit {
  private readonly api = inject(StudentApi);
  private readonly toast = inject(ToastService);
  protected readonly bookmarks = signal<ExamSummary[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal('');
  protected readonly page = signal(1);
  protected readonly totalPages = signal(0);
  protected readonly selected = signal<number[]>([]);
  protected search = '';
  protected readonly busy = signal(false);

  ngOnInit(): void { void this.load(); }
  protected async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const result = await firstValueFrom(this.api.bookmarks(this.page(), this.search.trim()));
      this.bookmarks.set(result.items);
      this.selected.set([]);
      this.totalPages.set(result.pagination.totalPages);
    } catch { this.error.set('Không tải được danh sách đề đã lưu.'); }
    finally { this.loading.set(false); }
  }
  protected changePage(page: number): void {
    if (page < 1 || page > this.totalPages()) return;
    this.page.set(page);
    void this.load();
  }
  protected searchBookmarks(): void { this.page.set(1); void this.load(); }
  protected toggle(id: number): void {
    this.selected.update(ids => ids.includes(id) ? ids.filter(x => x !== id) : [...ids, id]);
  }
  protected async removeSelected(): Promise<void> {
    if (!this.selected().length || this.busy()) return;
    this.busy.set(true);
    let removed = 0;
    for (const id of this.selected()) {
      try { await firstValueFrom(this.api.removeBookmark(id)); removed++; }
      catch { /* Keep the failed item selected after reload feedback. */ }
    }
    this.busy.set(false);
    this.toast.show(`Đã bỏ lưu ${removed}/${this.selected().length} đề.`, removed === this.selected().length ? 'success' : 'warning');
    await this.load();
  }
  protected async removeBookmark(examId: number): Promise<void> {
    try {
      await firstValueFrom(this.api.removeBookmark(examId));
      this.toast.show('Đã bỏ lưu đề.', 'success');
      await this.load();
    } catch { this.toast.show('Không thể bỏ lưu đề.', 'warning'); }
  }
}

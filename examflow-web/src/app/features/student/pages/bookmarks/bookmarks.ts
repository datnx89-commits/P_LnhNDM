import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { ExamSummary, StudentApi } from '../../services/student-api';

@Component({
  selector: 'ef-student-bookmarks', standalone: true,
  imports: [RouterLink, EfIcon],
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

  ngOnInit(): void { void this.load(); }
  protected async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const result = await firstValueFrom(this.api.bookmarks(this.page()));
      this.bookmarks.set(result.items);
      this.totalPages.set(result.pagination.totalPages);
    } catch { this.error.set('Không tải được danh sách đề đã lưu.'); }
    finally { this.loading.set(false); }
  }
  protected changePage(page: number): void {
    if (page < 1 || page > this.totalPages()) return;
    this.page.set(page);
    void this.load();
  }
  protected async removeBookmark(examId: number): Promise<void> {
    try {
      await firstValueFrom(this.api.removeBookmark(examId));
      this.toast.show('Đã bỏ lưu đề.', 'success');
      await this.load();
    } catch { this.toast.show('Không thể bỏ lưu đề.', 'warning'); }
  }
}

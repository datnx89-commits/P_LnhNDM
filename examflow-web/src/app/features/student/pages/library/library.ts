import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { CollectionSummary, ExamSummary, StudentApi } from '../../services/student-api';

@Component({
  selector: 'ef-student-library', standalone: true,
  imports: [FormsModule, RouterLink, EfIcon],
  templateUrl: './library.html', styleUrl: './library.css',
})
export class StudentLibraryPage implements OnInit {
  private readonly api = inject(StudentApi);
  private readonly toast = inject(ToastService);
  protected readonly exams = signal<ExamSummary[]>([]);
  protected readonly collections = signal<CollectionSummary[]>([]);
  protected readonly loading = signal(false);
  protected readonly error = signal('');
  protected readonly activeTab = signal<'exams' | 'collections'>('exams');
  protected readonly query = signal('');
  protected readonly selectedSubjectId = signal<number | null>(null);
  protected readonly selectedGradeId = signal<number | null>(null);
  protected readonly subjects = signal<{ id: number; name: string }[]>([]);
  protected readonly grades = signal<{ id: number; name: string }[]>([]);
  protected readonly page = signal(1);
  protected readonly totalPages = signal(0);
  protected readonly totalItems = signal(0);

  ngOnInit(): void { void this.load(); }

  protected async load(): Promise<void> {
    this.loading.set(true);
    this.error.set('');
    try {
      const query = {
        q: this.query().trim(), subjectId: this.selectedSubjectId(),
        gradeLevelId: this.selectedGradeId(), page: this.page(),
      };
      if (this.activeTab() === 'exams') {
        const result = await firstValueFrom(this.api.exams(query));
        this.exams.set(result.items);
        this.subjects.set(result.meta?.subjects ?? []);
        this.grades.set(result.meta?.gradeLevels ?? []);
        this.totalPages.set(result.pagination.totalPages);
        this.totalItems.set(result.pagination.totalItems);
      } else {
        const result = await firstValueFrom(this.api.collections(query));
        this.collections.set(result.items);
        this.totalPages.set(result.pagination.totalPages);
        this.totalItems.set(result.pagination.totalItems);
      }
    } catch {
      this.error.set('Không tải được thư viện. Vui lòng thử lại.');
    } finally { this.loading.set(false); }
  }

  protected changeTab(tab: 'exams' | 'collections'): void {
    this.activeTab.set(tab);
    this.page.set(1);
    void this.load();
  }
  protected search(): void { this.page.set(1); void this.load(); }
  protected changePage(page: number): void {
    if (page < 1 || page > this.totalPages()) return;
    this.page.set(page);
    void this.load();
  }
  protected resetFilters(): void {
    this.query.set('');
    this.selectedSubjectId.set(null);
    this.selectedGradeId.set(null);
    this.search();
  }
  protected async onToggleBookmark(exam: ExamSummary): Promise<void> {
    try {
      await firstValueFrom(exam.isBookmarked
        ? this.api.removeBookmark(exam.id) : this.api.addBookmark(exam.id));
      this.exams.update(items => items.map(item => item.id === exam.id
        ? { ...item, isBookmarked: !item.isBookmarked } : item));
      this.toast.show(exam.isBookmarked ? 'Đã bỏ lưu đề.' : 'Đã lưu đề.', 'success');
    } catch { this.toast.show('Không cập nhật được đề đã lưu.', 'warning'); }
  }
  protected async downloadCleanPdf(exam: ExamSummary): Promise<void> {
    try {
      const blob = await firstValueFrom(this.api.pdf(exam.id, exam.defaultPaperSize, false));
      const url = URL.createObjectURL(blob);
      const link = document.createElement('a');
      link.href = url;
      link.download = `exam-${exam.id}.pdf`;
      link.click();
      URL.revokeObjectURL(url);
    } catch { this.toast.show('Không tải được PDF.', 'warning'); }
  }
}

import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { MOCK_EXAMS, PaperSize, parseRawExamText } from '../../models/lecturer.mock';

@Component({
  selector: 'ef-lecturer-exam-detail',
  standalone: true,
  imports: [RouterLink, FormsModule, EfIcon],
  templateUrl: './exam-detail.html',
  styleUrl: './exam-detail.css',
})
export class LecturerExamDetailPage {
  private readonly route = inject(ActivatedRoute);
  private readonly toast = inject(ToastService);

  private readonly examId = Number(this.route.snapshot.paramMap.get('id') || 1);
  protected readonly exam = signal(MOCK_EXAMS.find((e) => e.id === this.examId) ?? MOCK_EXAMS[0]);
  protected readonly questions = computed(() => parseRawExamText(this.exam().rawText));
  protected readonly shareUrl = computed(
    () => `https://examflow.vn/share/${this.exam().shareSlug}`,
  );

  protected readonly showExportModal = signal(false);
  protected readonly showShareModal = signal(false);
  protected readonly exportPaper = signal<PaperSize>('A4');
  protected readonly exportVariants = signal('1');
  protected readonly exportIncludeKey = signal(true);

  protected downloadPdf(): void {
    this.showExportModal.set(false);
    this.toast.show(
      `Đang tải file PDF (${this.exportPaper()} · ${this.exportVariants()} mã đề)...`,
      'success',
    );
  }
}

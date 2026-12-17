import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { AnswerSheetExamOption, ApiHeaderTemplate, ApiPaperSize } from '../../models/authoring.model';
import { LecturerAuthoringApiService } from '../../services/lecturer-authoring-api';

@Component({
  selector: 'ef-lecturer-answer-sheets',
  standalone: true,
  imports: [FormsModule, EfIcon],
  templateUrl: './answer-sheets.html',
  styleUrl: './answer-sheets.css',
})
export class LecturerAnswerSheetsPage implements OnInit {
  private readonly api = inject(LecturerAuthoringApiService);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly headers = signal<ApiHeaderTemplate[]>([]);
  protected readonly exams = signal<AnswerSheetExamOption[]>([]);
  protected readonly selectedExamId = signal<number | null>(null);
  protected readonly questionCount = signal(40);
  protected readonly paperSize = signal<ApiPaperSize>('A4');
  protected readonly headerTemplateId = signal<number | null>(null);
  protected readonly showIdBoxes = signal(true);
  protected readonly batchVariantCount = signal(4);
  protected readonly exporting = signal(false);
  protected readonly options = ['A', 'B', 'C', 'D'];
  protected readonly quickCounts = [10, 20, 40, 50, 60, 100];

  protected readonly selectedHeaderName = computed(() => {
    const id = this.headerTemplateId();
    return this.headers().find((h) => h.id === id)?.name ?? null;
  });

  protected readonly questionNumbers = computed(() =>
    Array.from({ length: this.questionCount() }, (_, i) => i + 1),
  );

  ngOnInit(): void {
    this.api.getHeaderTemplates().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (list) => {
        this.headers.set(list);
        const def = list.find((h) => h.isDefault) ?? list[0];
        if (def) this.headerTemplateId.set(def.id);
      },
    });

    this.api.getAnswerSheetExams().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (list) => {
        this.exams.set(list);
        if (list.length > 0) this.onSelectExam(list[0].examId);
      },
    });
  }

  protected setQuestionCount(raw: number | string): void {
    const parsed = Math.trunc(Number(raw));
    if (!Number.isFinite(parsed) || parsed < 1) return;
    this.questionCount.set(Math.min(200, parsed));
  }

  protected onQuestionCountBlur(event: Event): void {
    const input = event.target as HTMLInputElement;
    const parsed = Math.trunc(Number(input.value));
    const clamped = Number.isFinite(parsed) && parsed >= 1 ? Math.min(200, parsed) : this.questionCount();
    this.questionCount.set(clamped);
    input.value = String(clamped);
  }

  protected onSelectExam(examId: number | null): void {
    this.selectedExamId.set(examId);
    if (!examId) return;
    const exam = this.exams().find((e) => e.examId === examId);
    if (!exam) return;
    if (exam.questionCount >= 1) {
      this.setQuestionCount(exam.questionCount);
    }
    const normalizedSize = (exam.defaultPaperSize || '').toUpperCase();
    if (normalizedSize === 'A4' || normalizedSize === 'A5' || normalizedSize === 'B5' || normalizedSize === 'LETTER') {
      this.paperSize.set(normalizedSize);
    }
  }

  protected exportOmrPdf(): void {
    this.exporting.set(true);
    this.api
      .exportAnswerSheetPdf({
        questionCount: this.questionCount(),
        paperSize: this.paperSize(),
        headerTemplateId: this.headerTemplateId(),
        showIdBoxes: this.showIdBoxes(),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.exporting.set(false);
          this.api.triggerDownload(res, `phieu_to_omr_${this.questionCount()}cau.pdf`);
          this.toast.show('Đã xuất PDF Phiếu tô đáp án.', 'success');
        },
        error: () => {
          this.exporting.set(false);
          this.toast.show('Không thể xuất PDF phiếu tô đáp án.', 'danger');
        },
      });
  }

  protected exportOmrKeyPdf(): void {
    const examId = this.selectedExamId();
    if (!examId) {
      this.toast.show('Vui lòng chọn 1 bài kiểm tra để tạo Phiếu tô Đáp án gốc.', 'warning');
      return;
    }

    this.exporting.set(true);
    this.api
      .exportAnswerSheetKeyPdf({
        examId,
        paperSize: this.paperSize(),
        headerTemplateId: this.headerTemplateId(),
        showIdBoxes: this.showIdBoxes(),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.exporting.set(false);
          this.api.triggerDownload(res, `omr_key_exam_${examId}.pdf`);
          this.toast.show('Đã xuất PDF Phiếu tô Đáp án gốc (Key).', 'success');
        },
        error: () => {
          this.exporting.set(false);
          this.toast.show('Xuất Phiếu tô Đáp án gốc thất bại.', 'danger');
        },
      });
  }

  protected exportOmrBatchPdf(): void {
    this.exporting.set(true);
    this.api
      .exportAnswerSheetBatchPdf({
        questionCount: this.questionCount(),
        paperSize: this.paperSize(),
        headerTemplateId: this.headerTemplateId(),
        showIdBoxes: this.showIdBoxes(),
        variantCount: this.batchVariantCount(),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.exporting.set(false);
          this.api.triggerDownload(res, `phieu_to_omr_${this.batchVariantCount()}ma.pdf`);
          this.toast.show(`Đã xuất gói PDF ${this.batchVariantCount()} mã phiếu tô OMR.`, 'success');
        },
        error: () => {
          this.exporting.set(false);
          this.toast.show('Xuất gói phiếu OMR thất bại.', 'danger');
        },
      });
  }

  protected exportOmrKeyCsv(): void {
    const examId = this.selectedExamId();
    if (!examId) return;
    this.api
      .exportAnswerSheetKeyCsv(examId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.api.triggerDownload(res, `omr_key_exam_${examId}.csv`);
          this.toast.show('Đã xuất bảng đáp án OMR (.CSV).', 'success');
        },
      });
  }
}

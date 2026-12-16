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
        if (list.length > 0) this.selectedExamId.set(list[0].examId);
      },
    });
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

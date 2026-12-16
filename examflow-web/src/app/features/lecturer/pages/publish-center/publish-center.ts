import { Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import {
  ApiHeaderTemplate,
  ApiPaperSize,
  ApiPrintLayoutPreset,
  VariantBalanceReport,
  VariantPreviewItem,
} from '../../models/authoring.model';
import { LecturerAuthoringApiService } from '../../services/lecturer-authoring-api';

@Component({
  selector: 'ef-lecturer-publish-center',
  standalone: true,
  imports: [FormsModule, RouterLink, EfIcon],
  templateUrl: './publish-center.html',
  styleUrl: './publish-center.css',
})
export class LecturerPublishCenterPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(LecturerAuthoringApiService);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly examId = signal(0);
  protected readonly examTitle = signal('');
  protected readonly headers = signal<ApiHeaderTemplate[]>([]);
  protected readonly presets = signal<ApiPrintLayoutPreset[]>([]);

  protected readonly paperSize = signal<ApiPaperSize>('A4');
  protected readonly headerTemplateId = signal<number | null>(null);
  protected readonly presetId = signal<number | null>(null);
  protected readonly shuffleQuestions = signal(true);
  protected readonly shuffleOptions = signal(true);
  protected readonly variantCount = signal(3);
  protected readonly includeAnswerKey = signal(true);
  protected readonly qrEnabled = signal(true);
  protected readonly includeAnswersInTextExport = signal(true);

  protected readonly variants = signal<VariantPreviewItem[]>([]);
  protected readonly balanceReports = signal<VariantBalanceReport[]>([]);
  protected readonly busy = signal(false);

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id') || 0);
    this.examId.set(id);
    if (id > 0) {
      this.api.getExamDetail(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: (exam) => {
          this.examTitle.set(exam.title);
          this.paperSize.set(exam.defaultPaperSize);
          this.headerTemplateId.set(exam.headerTemplateId ?? null);
          this.presetId.set(exam.printLayoutPresetId ?? null);
        },
      });
    }

    this.api.getHeaderTemplates().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (l) => this.headers.set(l) });
    this.api.getPrintLayoutPresets().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({ next: (l) => this.presets.set(l) });
  }

  protected previewVariants(): void {
    this.busy.set(true);
    this.api
      .previewVariants(this.examId(), {
        shuffleQuestions: this.shuffleQuestions(),
        shuffleOptions: this.shuffleOptions(),
        variantCount: this.variantCount(),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (list) => {
          this.variants.set(list);
          this.busy.set(false);
          this.toast.show(`Đã xem trước ${list.length} mã đề (BR-08: không thay đổi đề gốc).`, 'success');
        },
        error: () => {
          this.busy.set(false);
          this.toast.show('Không xem trước được mã đề.', 'danger');
        },
      });
  }

  protected analyzeBalance(): void {
    this.api
      .getVariantBalanceReport(this.examId(), {
        shuffleQuestions: this.shuffleQuestions(),
        shuffleOptions: this.shuffleOptions(),
        variantCount: this.variantCount(),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (list) => {
          this.balanceReports.set(list);
          this.toast.show('Đã phân tích độ cân bằng đáp án A/B/C/D.', 'success');
        },
      });
  }

  protected exportPdf(singleOnly: boolean): void {
    const count = singleOnly ? 1 : this.variantCount();
    this.api
      .exportExamPdf(this.examId(), this.buildExportPayload(count))
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.api.triggerDownload(res, `exam_${this.examId()}_${count}ma.${count > 1 ? 'zip' : 'pdf'}`);
          this.toast.show('Đã xuất đề thành công.', 'success');
        },
      });
  }

  protected exportAnswerKeyPdf(): void {
    this.api.exportAnswerKeyPdf(this.examId()).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        this.api.triggerDownload(res, `exam_${this.examId()}_dap_an.pdf`);
        this.toast.show('Đã xuất PDF Bảng đáp án & Lời giải.', 'success');
      },
    });
  }

  protected exportMultiVariantKeyPdf(): void {
    this.api
      .exportMultiVariantKeyPdf(this.examId(), {
        shuffleQuestions: this.shuffleQuestions(),
        shuffleOptions: this.shuffleOptions(),
        variantCount: this.variantCount(),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.api.triggerDownload(res, `exam_${this.examId()}_bang_dap_an_${this.variantCount()}ma.pdf`);
          this.toast.show('Đã xuất PDF Bảng đáp án tổng hợp nhiều mã.', 'success');
        },
      });
  }

  protected exportTxt(): void {
    this.api
      .exportExamTxt(this.examId(), this.includeAnswersInTextExport())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.api.triggerDownload(res, `exam_${this.examId()}.txt`);
          this.toast.show('Đã xuất file .TXT.', 'success');
        },
      });
  }

  protected exportDocx(): void {
    this.api
      .exportExamDocx(this.examId(), this.includeAnswersInTextExport())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.api.triggerDownload(res, `exam_${this.examId()}.docx`);
          this.toast.show('Đã xuất file Word .DOCX.', 'success');
        },
      });
  }

  protected exportAnswerKeyCsv(): void {
    this.api.exportAnswerKeyCsv(this.examId()).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        this.api.triggerDownload(res, `answer_key_exam_${this.examId()}.csv`);
        this.toast.show('Đã xuất bảng đáp án CSV.', 'success');
      },
    });
  }

  protected exportBundleZip(): void {
    this.api
      .exportBundleZip(this.examId(), this.buildExportPayload(this.variantCount()))
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.api.triggerDownload(res, `exam_${this.examId()}_tron_bo.zip`);
          this.toast.show('Đã xuất gói trọn bộ xuất bản (.ZIP).', 'success');
        },
      });
  }

  private buildExportPayload(variantCount: number) {
    return {
      paperSize: this.paperSize(),
      headerTemplateId: this.headerTemplateId(),
      printLayoutPresetId: this.presetId(),
      shuffleQuestions: this.shuffleQuestions(),
      shuffleOptions: this.shuffleOptions(),
      variantCount,
      includeAnswerKey: this.includeAnswerKey(),
      qrEnabled: this.qrEnabled(),
    };
  }
}

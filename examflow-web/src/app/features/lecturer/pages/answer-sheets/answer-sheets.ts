import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { ApiHeaderTemplate, ApiPaperSize } from '../../models/authoring.model';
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
  protected readonly questionCount = signal(40);
  protected readonly paperSize = signal<ApiPaperSize>('A4');
  protected readonly headerTemplateId = signal<number | null>(null);
  protected readonly showIdBoxes = signal(true);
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
    this.api
      .getHeaderTemplates()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (list) => {
          this.headers.set(list);
          const def = list.find((h) => h.isDefault) ?? list[0];
          if (def) {
            this.headerTemplateId.set(def.id);
          }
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
          if (!res.body) return;
          const url = URL.createObjectURL(res.body);
          const a = document.createElement('a');
          a.href = url;
          a.download = `phieu_to_omr_${this.questionCount()}cau_${this.paperSize().toLowerCase()}.pdf`;
          a.click();
          URL.revokeObjectURL(url);
          this.toast.show('Đã xuất PDF Phiếu tô đáp án.', 'success');
        },
        error: () => {
          this.exporting.set(false);
          this.toast.show('Không thể xuất PDF phiếu tô đáp án.', 'danger');
        },
      });
  }
}

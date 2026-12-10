import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import {
  DEFAULT_RAW_EXAM_TEXT,
  MaterialType,
  MOCK_EXAMS,
  MOCK_FOLDERS,
  MOCK_HEADER_TEMPLATES,
  MOCK_PRINT_PRESETS,
  PaperSize,
  ParsedQuestion,
  parseRawExamText,
} from '../../models/lecturer.mock';

@Component({
  selector: 'ef-lecturer-exam-editor',
  standalone: true,
  imports: [RouterLink, FormsModule, EfIcon],
  templateUrl: './exam-editor.html',
  styleUrl: './exam-editor.css',
})
export class LecturerExamEditorPage {
  private readonly route = inject(ActivatedRoute);
  private readonly toast = inject(ToastService);

  protected readonly folders = MOCK_FOLDERS;
  protected readonly templates = MOCK_HEADER_TEMPLATES;
  protected readonly presets = MOCK_PRINT_PRESETS;

  private readonly routeId = Number(this.route.snapshot.paramMap.get('id') || 0);
  private readonly existingExam = MOCK_EXAMS.find((e) => e.id === this.routeId);

  protected readonly isEdit = signal(Boolean(this.existingExam));
  protected readonly isDirty = signal(false);

  protected readonly title = signal(this.existingExam?.title ?? 'Kiểm tra 15 phút - Chương 2');
  protected readonly folderId = signal<number>(this.existingExam?.folderId ?? 2);
  protected readonly materialType = signal<MaterialType>(this.existingExam?.materialType ?? 'EXAM');
  protected readonly headerTemplateId = signal<number>(1);
  protected readonly paperSize = signal<PaperSize>(this.existingExam?.paperSize ?? 'A4');
  protected readonly presetId = signal<number>(1);
  protected readonly rawText = signal(this.existingExam?.rawText ?? DEFAULT_RAW_EXAM_TEXT);

  protected readonly editorTab = signal<'raw' | 'parsed'>('raw');
  protected readonly shuffleQuestions = signal(false);
  protected readonly shuffleOptions = signal(false);
  protected readonly variantCount = signal(1);
  protected readonly showQr = signal(true);
  protected readonly showKey = signal(true);

  protected readonly parsedQuestions = computed(() => parseRawExamText(this.rawText()));
  protected readonly answeredCount = computed(
    () => this.parsedQuestions().filter((q) => q.options.some((o) => o.isCorrect)).length,
  );
  protected readonly activeHeader = computed(
    () => this.templates.find((t) => t.id === this.headerTemplateId()) ?? this.templates[0],
  );
  protected readonly activePreset = computed(
    () => this.presets.find((p) => p.id === this.presetId()) ?? this.presets[0],
  );
  protected readonly variantCodes = computed(() =>
    Array.from({ length: this.variantCount() }, (_, i) => String(101 + i)),
  );

  protected readonly previewQuestions = computed<ParsedQuestion[]>(() => {
    const base = this.parsedQuestions().map((q) => ({
      ...q,
      options: q.options.map((o) => ({ ...o })),
    }));
    const ordered = this.shuffleQuestions() ? [...base].reverse() : base;
    if (!this.shuffleOptions()) return ordered;
    const labels = ['A', 'B', 'C', 'D', 'E', 'F', 'G', 'H'];
    return ordered.map((q) => ({
      ...q,
      options: [...q.options].reverse().map((opt, idx) => ({
        ...opt,
        label: labels[idx] ?? opt.label,
      })),
    }));
  });

  protected onFieldChange<T>(sig: ReturnType<typeof signal<T>>, value: T): void {
    sig.set(value);
    this.isDirty.set(true);
  }

  protected hasCorrect(q: ParsedQuestion): boolean {
    return q.options.some((o) => o.isCorrect);
  }

  protected correctLabels(q: ParsedQuestion): string {
    const hits = q.options.filter((o) => o.isCorrect).map((o) => o.label);
    return hits.length > 0 ? hits.join(',') : '—';
  }

  protected onImportFile(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;
    if (file.name.toLowerCase().endsWith('.txt')) {
      const reader = new FileReader();
      reader.onload = () => {
        if (typeof reader.result === 'string') {
          this.rawText.set(reader.result);
          this.isDirty.set(true);
          this.toast.show(`Đã nạp nội dung từ ${file.name}.`, 'success');
        }
      };
      reader.readAsText(file);
    } else {
      this.toast.show(`Đã nhận file ${file.name} để trích xuất câu hỏi.`, 'info');
    }
    input.value = '';
  }

  protected exportPdf(): void {
    this.toast.show(
      `Đang xuất PDF (${this.paperSize()} · ${this.variantCount()} mã đề)...`,
      'info',
    );
  }

  protected saveExam(): void {
    if (!this.title().trim()) {
      this.toast.show('Vui lòng nhập tiêu đề bài kiểm tra.', 'warning');
      return;
    }
    this.isDirty.set(false);
    this.toast.show(`Đã lưu "${this.title()}" vào thư mục.`, 'success');
  }
}

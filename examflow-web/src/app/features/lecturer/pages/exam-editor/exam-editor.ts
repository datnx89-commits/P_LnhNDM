import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import {
  ApiHeaderTemplate,
  ApiMaterialType,
  ApiPaperSize,
  ApiPrintLayoutPreset,
  ExamAuthoringSummary,
  FolderTreeNode,
  ShareExamResponse,
} from '../../models/authoring.model';
import {
  DEFAULT_RAW_EXAM_TEXT,
  LecturerFolder,
  MOCK_FOLDERS,
  ParsedQuestion,
  parseRawExamText,
} from '../../models/lecturer.mock';
import { LecturerAuthoringApiService } from '../../services/lecturer-authoring-api';

@Component({
  selector: 'ef-lecturer-exam-editor',
  standalone: true,
  imports: [RouterLink, FormsModule, EfIcon],
  templateUrl: './exam-editor.html',
  styleUrl: './exam-editor.css',
})
export class LecturerExamEditorPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(LecturerAuthoringApiService);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly folders = signal<LecturerFolder[]>(MOCK_FOLDERS);
  protected readonly templates = signal<ApiHeaderTemplate[]>([]);
  protected readonly presets = signal<ApiPrintLayoutPreset[]>([]);

  protected readonly examId = signal<number | null>(null);
  protected readonly isEdit = computed(() => this.examId() !== null);
  protected readonly isDirty = signal(false);
  protected readonly saving = signal(false);
  protected readonly exporting = signal(false);
  protected readonly importing = signal(false);
  protected readonly syntaxWarnings = signal<string[]>([]);

  protected readonly title = signal('Kiểm tra 15 phút - Chương 2');
  protected readonly folderId = signal<number>(2);
  protected readonly materialType = signal<ApiMaterialType>('MULTIPLE_CHOICE_EXAM');
  protected readonly headerTemplateId = signal<number | null>(null);
  protected readonly paperSize = signal<ApiPaperSize>('A4');
  protected readonly presetId = signal<number | null>(null);
  protected readonly rawText = signal(DEFAULT_RAW_EXAM_TEXT);

  protected readonly editorTab = signal<'raw' | 'parsed'>('raw');
  protected readonly shuffleQuestions = signal(false);
  protected readonly shuffleOptions = signal(false);
  protected readonly variantCount = signal(1);
  protected readonly showQr = signal(true);
  protected readonly showKey = signal(true);

  protected readonly showShareModal = signal(false);
  protected readonly shareInfo = signal<ShareExamResponse | null>(null);
  protected readonly sharing = signal(false);
  protected readonly summary = signal<ExamAuthoringSummary | null>(null);

  protected readonly parsedQuestions = computed(() => parseRawExamText(this.rawText()));
  protected readonly answeredCount = computed(
    () => this.parsedQuestions().filter((q) => q.options.some((o) => o.isCorrect)).length,
  );
  protected readonly activeHeader = computed(() => {
    const id = this.headerTemplateId();
    return this.templates().find((t) => t.id === id) ?? null;
  });
  protected readonly activePreset = computed(() => {
    const id = this.presetId();
    return this.presets().find((p) => p.id === id) ?? null;
  });
  protected readonly activeColumns = computed<1 | 2>(() => this.activePreset()?.columnCount ?? 1);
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

  ngOnInit(): void {
    const queryFolderId = Number(this.route.snapshot.queryParamMap.get('folderId') || 0);
    if (queryFolderId > 0) {
      this.folderId.set(queryFolderId);
    }

    this.loadMetadata();

    const routeId = Number(this.route.snapshot.paramMap.get('id') || 0);
    if (routeId > 0) {
      this.examId.set(routeId);
      this.api
        .getExamDetail(routeId)
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe({
          next: (exam) => {
            this.title.set(exam.title);
            this.folderId.set(exam.folderId);
            this.materialType.set(exam.materialType);
            this.paperSize.set(exam.defaultPaperSize);
            this.headerTemplateId.set(exam.headerTemplateId ?? null);
            this.presetId.set(exam.printLayoutPresetId ?? null);
            if (exam.rawSourceText) {
              this.rawText.set(exam.rawSourceText);
            }
            this.showQr.set(exam.qrEnabledOnPrint);
            this.isDirty.set(false);
          },
          error: () => {
            this.toast.show('Không tải được chi tiết đề từ server.', 'warning');
          },
        });
    }
  }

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

  protected checkSyntaxServer(): void {
    const localError = this.validateRawExamText();
    if (localError) {
      this.syntaxWarnings.set([localError]);
      this.toast.show(localError, 'warning');
      return;
    }

    this.api
      .parsePreview(this.rawText())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.syntaxWarnings.set(res.warnings);
          if (res.isValid) {
            this.toast.show(`Cú pháp hợp lệ (${res.questionCount} câu hỏi).`, 'success');
          } else {
            this.toast.show(`Phát hiện ${res.warnings.length} cảnh báo cú pháp.`, 'warning');
          }
        },
        error: () => this.toast.show('Không thể kiểm tra cú pháp trên server.', 'danger'),
      });
  }

  protected normalizeTextServer(): void {
    const localError = this.validateRawExamText();
    if (localError) {
      this.syntaxWarnings.set([localError]);
      this.toast.show(localError, 'warning');
      return;
    }

    this.api
      .normalizeText(this.rawText())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.rawText.set(res.normalizedText);
          this.isDirty.set(true);
          this.toast.show(`Đã chuẩn hóa ${res.questionCount} câu hỏi.`, 'success');
        },
        error: () => this.toast.show('Không thể chuẩn hóa văn bản.', 'danger'),
      });
  }

  private validateRawExamText(): string | null {
    const raw = this.rawText().replace(/\r\n/g, '\n').trim();
    if (!raw) {
      return 'Vui lòng nhập nội dung câu hỏi trước khi tiếp tục.';
    }

    const blocks = raw
      .split(/\n\s*\n+/)
      .map((b) => b.trim())
      .filter(Boolean);

    const optionRe = /^(\*)?([A-H])[\.\)]\s*(.*)$/i;
    const expRe = /^(?:Giải thích|Explanation)\s*:/i;

    for (let i = 0; i < blocks.length; i++) {
      const lines = blocks[i]
        .split('\n')
        .map((l) => l.trim())
        .filter(Boolean);

      const optionLines = lines.filter((l) => optionRe.test(l));
      const stemLines = lines.filter((l) => !optionRe.test(l) && !expRe.test(l));
      const stemText = stemLines.join(' ').replace(/^(?:Câu|Question)\s+\d+\s*[:\.]\s*/i, '').trim();

      if (!stemText) {
        return `Câu ${i + 1} đang thiếu nội dung câu hỏi.`;
      }

      if (optionLines.length < 2) {
        return `Câu ${i + 1} chưa có đủ phương án lựa chọn (cần tối thiểu 2 phương án A., B. — không chấp nhận đoạn văn bản thuần).`;
      }

      const emptyOpt = optionLines.some((l) => {
        const m = optionRe.exec(l);
        return !m || !m[3].trim();
      });
      if (emptyOpt) {
        return `Câu ${i + 1} có phương án bị để trống nội dung.`;
      }

      const correctCount = optionLines.filter((l) => l.startsWith('*')).length;
      if (correctCount === optionLines.length) {
        return `Câu ${i + 1} không được chọn tất cả phương án đều là đáp án đúng.`;
      }
    }

    return null;
  }

  protected onAppendImportFile(event: Event): void {
    const id = this.examId();
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file || id === null) {
      input.value = '';
      return;
    }

    this.importing.set(true);
    this.api
      .appendImportQuestions(id, file)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (updated) => {
          this.importing.set(false);
          if (updated.rawSourceText) this.rawText.set(updated.rawSourceText);
          this.isDirty.set(false);
          this.toast.show(`Đã nối thêm câu hỏi (tổng ${updated.questionCount} câu).`, 'success');
        },
        error: (err) => {
          this.importing.set(false);
          this.toast.show(err?.error?.detail ?? 'Nhập nối thêm thất bại.', 'danger');
        },
      });
    input.value = '';
  }

  protected savePrintConfigOnly(): void {
    const id = this.examId();
    if (id === null) {
      this.toast.show('Cần lưu đề trước khi lưu cấu hình in.', 'warning');
      return;
    }

    this.api
      .updatePrintConfig(id, {
        defaultPaperSize: this.paperSize(),
        headerTemplateId: this.headerTemplateId(),
        printLayoutPresetId: this.presetId(),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => this.toast.show('Đã cập nhật nhanh cấu hình in mặc định.', 'success'),
        error: () => this.toast.show('Cập nhật cấu hình in thất bại.', 'danger'),
      });
  }

  protected syncRawTextFromDb(): void {
    const id = this.examId();
    if (id === null) return;
    this.api
      .syncRawText(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (updated) => {
          if (updated.rawSourceText) this.rawText.set(updated.rawSourceText);
          this.isDirty.set(false);
          this.toast.show('Đã đồng bộ văn bản gốc từ danh sách câu hỏi.', 'success');
        },
      });
  }

  protected loadAuthoringSummary(): void {
    const id = this.examId();
    if (id === null) {
      this.toast.show('Cần lưu đề trước khi xem thống kê cấu trúc.', 'warning');
      return;
    }

    this.api
      .getAuthoringSummary(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.summary.set(res);
          this.toast.show(`Đề có ${res.totalQuestions} câu (${res.answeredCount} có đáp án).`, 'info');
        },
      });
  }

  protected onImportFile(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;

    const lower = file.name.toLowerCase();
    if (!lower.endsWith('.txt') && !lower.endsWith('.docx')) {
      this.toast.show('Chỉ hỗ trợ file .txt hoặc .docx.', 'warning');
      input.value = '';
      return;
    }

    this.importing.set(true);
    this.api
      .importExam(file, this.folderId(), {
        title: this.title().trim() || undefined,
        materialType: this.materialType(),
        defaultPaperSize: this.paperSize(),
        headerTemplateId: this.headerTemplateId(),
        printLayoutPresetId: this.presetId(),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (created) => {
          this.importing.set(false);
          this.examId.set(created.id);
          this.title.set(created.title);
          if (created.rawSourceText) {
            this.rawText.set(created.rawSourceText);
          }
          this.isDirty.set(false);
          this.toast.show(`Đã import "${created.title}" (${created.questionCount} câu).`, 'success');
          this.router.navigate(['/lecturer/exams', created.id, 'edit'], { replaceUrl: true });
        },
        error: (err) => {
          this.importing.set(false);
          const detail = err?.error?.detail ?? 'Import file thất bại. Kiểm tra lại cú pháp hoặc thư mục lưu trữ.';
          this.toast.show(detail, 'danger');
        },
      });

    input.value = '';
  }

  protected saveExam(): void {
    const cleanTitle = this.title().trim();
    if (cleanTitle.length < 2 || cleanTitle.length > 100) {
      this.toast.show('Tiêu đề bài kiểm tra cần từ 2 đến 100 ký tự.', 'warning');
      return;
    }

    const localError = this.validateRawExamText();
    if (localError) {
      this.syntaxWarnings.set([localError]);
      this.toast.show(localError, 'warning');
      return;
    }

    this.saving.set(true);
    const payload = {
      title: cleanTitle,
      folderId: this.folderId(),
      materialType: this.materialType(),
      rawSourceText: this.rawText(),
      defaultPaperSize: this.paperSize(),
      headerTemplateId: this.headerTemplateId(),
      printLayoutPresetId: this.presetId(),
    };

    const currentId = this.examId();
    const request$ =
      currentId !== null
        ? this.api.updateExam(currentId, payload)
        : this.api.createExam(payload);

    request$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (saved) => {
        this.saving.set(false);
        this.examId.set(saved.id);
        this.isDirty.set(false);
        this.syntaxWarnings.set([]);
        this.toast.show(`Đã lưu "${saved.title}" (${saved.questionCount} câu).`, 'success');
        if (currentId === null) {
          this.router.navigate(['/lecturer/exams', saved.id, 'edit'], { replaceUrl: true });
        }
      },
      error: (err) => {
        this.saving.set(false);
        const detail = err?.error?.detail ?? 'Lưu đề thất bại. Kiểm tra lại thư mục và cú pháp câu hỏi.';
        this.toast.show(detail, 'danger');
      },
    });
  }

  protected exportPdf(): void {
    const id = this.examId();
    if (id === null) {
      this.toast.show('Vui lòng bấm "Lưu vào thư mục" trước khi xuất PDF.', 'warning');
      return;
    }

    this.exporting.set(true);
    this.api
      .exportExamPdf(id, {
        paperSize: this.paperSize(),
        headerTemplateId: this.headerTemplateId(),
        printLayoutPresetId: this.presetId(),
        shuffleQuestions: this.shuffleQuestions(),
        shuffleOptions: this.shuffleOptions(),
        variantCount: this.variantCount(),
        includeAnswerKey: this.showKey(),
        qrEnabled: this.showQr(),
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.exporting.set(false);
          if (!res.body) return;
          const isZip = res.headers.get('content-type')?.includes('zip') || this.variantCount() > 1;
          const ext = isZip ? 'zip' : 'pdf';
          const url = URL.createObjectURL(res.body);
          const a = document.createElement('a');
          a.href = url;
          a.download = `exam_${id}_${this.variantCount()}ma.${ext}`;
          a.click();
          URL.revokeObjectURL(url);
          this.toast.show(`Đã xuất file .${ext.toUpperCase()} thành công.`, 'success');
        },
        error: () => {
          this.exporting.set(false);
          this.toast.show('Xuất PDF thất bại.', 'danger');
        },
      });
  }

  protected openShareModal(): void {
    const id = this.examId();
    if (id === null) {
      this.toast.show('Vui lòng lưu đề trước khi tạo Link & Mã QR chia sẻ.', 'warning');
      return;
    }

    this.sharing.set(true);
    this.showShareModal.set(true);
    this.api
      .configureShare(id, this.showQr())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.sharing.set(false);
          this.shareInfo.set(res);
          this.showQr.set(res.qrEnabledOnPrint);
        },
        error: () => {
          this.sharing.set(false);
          this.toast.show('Không thể tạo liên kết chia sẻ.', 'danger');
        },
      });
  }

  protected copyShareLink(): void {
    const info = this.shareInfo();
    if (!info) return;
    const fullUrl = `${window.location.origin}${info.sharePath}`;
    navigator.clipboard.writeText(fullUrl).then(() => {
      this.toast.show('Đã sao chép liên kết chia sẻ.', 'success');
    });
  }

  private loadMetadata(): void {
    this.api
      .getHeaderTemplates()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (list) => {
          this.templates.set(list);
          if (this.headerTemplateId() === null) {
            const def = list.find((t) => t.isDefault) ?? list[0];
            if (def) this.headerTemplateId.set(def.id);
          }
        },
      });

    this.api
      .getPrintLayoutPresets()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (list) => {
          this.presets.set(list);
          if (this.presetId() === null) {
            const def = list.find((p) => p.isDefault) ?? list[0];
            if (def) this.presetId.set(def.id);
          }
        },
      });

    this.api
      .getAuthoringFolders()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (list) => {
          const flat = this.flattenFolders(list);
          if (flat.length > 0) {
            this.folders.set(flat);
            const level2 = flat.find((f) => f.level >= 2) ?? flat[0];
            if (!flat.some((f) => f.id === this.folderId())) {
              this.folderId.set(level2.id);
            }
          }
        },
      });
  }

  private flattenFolders(nodes: FolderTreeNode[]): LecturerFolder[] {
    const result: LecturerFolder[] = [];
    const walk = (items: FolderTreeNode[]) => {
      for (const n of items) {
        result.push({
          id: n.id,
          name: n.name,
          level: n.level,
          parentId: n.parentId,
          subjectId: 0,
          subjectName: '',
        });
        if (n.children?.length) walk(n.children);
      }
    };
    walk(nodes);
    return result;
  }
}

import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { extractApiError } from '@shared/utils/http-error';
import { environment } from '../../../../../environments/environment';
import { LecturerExamDetail } from '../../models/lecturer-workspace.model';
import { LecturerWorkspaceApiService } from '../../services/lecturer-workspace-api';

interface EditableOption {
  optionOrder: number;
  optionLabel: string;
  content: string;
  isCorrect: boolean;
}

interface EditableQuestion {
  questionOrder: number;
  questionType: string;
  content: string;
  explanation: string;
  options: EditableOption[];
}

@Component({
  selector: 'ef-lecturer-exam-detail',
  standalone: true,
  imports: [RouterLink, FormsModule, EfIcon],
  templateUrl: './exam-detail.html',
  styleUrl: './exam-detail.css',
})
export class LecturerExamDetailPage implements OnInit {
  private readonly api = inject(LecturerWorkspaceApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly editMode = signal(false);
  protected readonly exam = signal<LecturerExamDetail | null>(null);
  protected readonly questions = computed(() => this.exam()?.questions ?? []);
  protected readonly shareUrl = computed(() => {
    const slug = this.exam()?.shareSlug;
    return slug ? `${window.location.origin}/share/${slug}` : '';
  });
  protected readonly shareQrImageUrl = computed(() => {
    const slug = this.exam()?.shareSlug;
    return slug
      ? `${environment.apiBaseUrl}/share/${encodeURIComponent(slug)}/qr-png?origin=${encodeURIComponent(window.location.origin)}`
      : '';
  });

  protected readonly editTitle = signal('');
  protected readonly editPaperSize = signal('A4');
  protected readonly editQuestions = signal<EditableQuestion[]>([]);

  protected readonly showShareModal = signal(false);

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (!id) return;
    const autoEdit = this.route.snapshot.queryParamMap.get('edit') === 'true';
    this.loadExam(id, autoEdit);
  }

  protected startEdit(): void {
    const current = this.exam();
    if (!current) return;

    this.editTitle.set(current.title);
    this.editPaperSize.set(current.defaultPaperSize || 'A4');
    this.editQuestions.set(
      current.questions.map((q) => ({
        questionOrder: q.questionOrder,
        questionType: q.questionType,
        content: q.content,
        explanation: q.explanation ?? '',
        options: q.options.map((o) => ({
          optionOrder: o.optionOrder,
          optionLabel: o.optionLabel,
          content: o.content,
          isCorrect: o.isCorrect,
        })),
      })),
    );
    this.editMode.set(true);
  }

  protected openShareModal(): void {
    const current = this.exam();
    if (!current) return;
    if (current.isModeratedHidden) {
      this.toast.show('Bài kiểm tra đang bị Quản trị viên tạm ẩn nên chưa thể chia sẻ Link & mã QR.', 'warning');
      return;
    }
    if (current.visibility !== 'PUBLIC' || !current.shareSlug) {
      this.toast.show('Chỉ bài kiểm tra ở trạng thái Công khai mới có Link & mã QR quét nhanh.', 'warning');
      return;
    }
    this.showShareModal.set(true);
  }

  protected copyShareUrl(): void {
    const url = this.shareUrl();
    if (!url) return;
    navigator.clipboard?.writeText(url).catch(() => undefined);
    this.toast.show('Đã sao chép link chia sẻ bài kiểm tra.', 'success');
  }

  protected cancelEdit(): void {
    this.editMode.set(false);
  }

  protected changeQuestionType(qIndex: number, nextType: 'SINGLE_CHOICE' | 'MULTIPLE_CHOICE'): void {
    this.editQuestions.update((list) =>
      list.map((q, qi) => {
        if (qi !== qIndex) return q;
        if (nextType === 'SINGLE_CHOICE') {
          let keptOne = false;
          return {
            ...q,
            questionType: nextType,
            options: q.options.map((o) => {
              if (o.isCorrect && !keptOne) {
                keptOne = true;
                return o;
              }
              return { ...o, isCorrect: false };
            }),
          };
        }
        return { ...q, questionType: nextType };
      }),
    );
  }

  protected toggleCorrectOption(qIndex: number, oIndex: number): void {
    this.editQuestions.update((list) =>
      list.map((q, qi) => {
        if (qi !== qIndex) return q;
        const isSingle = q.questionType === 'SINGLE_CHOICE';
        return {
          ...q,
          options: q.options.map((o, oi) => ({
            ...o,
            isCorrect: isSingle ? (oi === oIndex ? !o.isCorrect : false) : oi === oIndex ? !o.isCorrect : o.isCorrect,
          })),
        };
      }),
    );
  }

  protected addOption(qIndex: number): void {
    this.editQuestions.update((list) =>
      list.map((q, qi) => {
        if (qi !== qIndex) return q;
        const nextOrder = q.options.length + 1;
        const label = String.fromCharCode(64 + nextOrder);
        return {
          ...q,
          options: [...q.options, { optionOrder: nextOrder, optionLabel: label, content: '', isCorrect: false }],
        };
      }),
    );
  }

  protected removeOption(qIndex: number, oIndex: number): void {
    this.editQuestions.update((list) =>
      list.map((q, qi) => {
        if (qi !== qIndex || q.options.length <= 2) return q;
        const remaining = q.options
          .filter((_, oi) => oi !== oIndex)
          .map((o, idx) => ({ ...o, optionOrder: idx + 1, optionLabel: String.fromCharCode(65 + idx) }));
        return { ...q, options: remaining };
      }),
    );
  }

  protected addQuestion(): void {
    this.editQuestions.update((list) => [
      ...list,
      {
        questionOrder: list.length + 1,
        questionType: 'SINGLE_CHOICE',
        content: '',
        explanation: '',
        options: [
          { optionOrder: 1, optionLabel: 'A', content: '', isCorrect: true },
          { optionOrder: 2, optionLabel: 'B', content: '', isCorrect: false },
          { optionOrder: 3, optionLabel: 'C', content: '', isCorrect: false },
          { optionOrder: 4, optionLabel: 'D', content: '', isCorrect: false },
        ],
      },
    ]);
  }

  protected removeQuestion(qIndex: number): void {
    this.editQuestions.update((list) => {
      if (list.length <= 1) return list;
      return list.filter((_, i) => i !== qIndex).map((q, idx) => ({ ...q, questionOrder: idx + 1 }));
    });
  }

  protected saveInlineEdit(): void {
    const current = this.exam();
    if (!current) return;

    const title = this.editTitle().trim();
    if (title.length < 2 || title.length > 100) {
      this.toast.show('Tiêu đề bài kiểm tra cần từ 2 đến 100 ký tự.', 'warning');
      return;
    }

    const qs = this.editQuestions();
    if (qs.length === 0) {
      this.toast.show('Bài kiểm tra cần có ít nhất 1 câu hỏi.', 'warning');
      return;
    }

    for (let i = 0; i < qs.length; i++) {
      const qContent = qs[i].content.trim();
      if (!qContent) {
        this.toast.show(`Câu ${i + 1} chưa có nội dung.`, 'warning');
        return;
      }
      if (qContent.length > 100) {
        this.toast.show(`Nội dung Câu ${i + 1} không được vượt quá 100 ký tự.`, 'warning');
        return;
      }
      if (qs[i].explanation.trim().length > 100) {
        this.toast.show(`Giải thích của Câu ${i + 1} không được vượt quá 100 ký tự.`, 'warning');
        return;
      }
      if (qs[i].questionType !== 'TEXT_ONLY') {
        for (let j = 0; j < qs[i].options.length; j++) {
          const optContent = qs[i].options[j].content.trim();
          if (!optContent) {
            this.toast.show(`Câu ${i + 1} có phương án đang để trống.`, 'warning');
            return;
          }
          if (optContent.length > 100) {
            this.toast.show(
              `Phương án ${qs[i].options[j].optionLabel} của Câu ${i + 1} không được vượt quá 100 ký tự.`,
              'warning',
            );
            return;
          }
        }
        if (qs[i].options.length > 0 && qs[i].options.every((o) => o.isCorrect)) {
          this.toast.show(`Câu ${i + 1} không được chọn tất cả phương án đều là đáp án đúng.`, 'warning');
          return;
        }
      }
    }

    const normalizedQuestions = qs.map((q, idx) => ({
      questionOrder: idx + 1,
      questionType: q.questionType,
      content: q.content.trim(),
      explanation: q.explanation.trim() || null,
      options: q.options.map((o, oi) => ({
        optionOrder: oi + 1,
        optionLabel: String.fromCharCode(65 + oi),
        content: o.content.trim(),
        isCorrect: o.isCorrect,
      })),
    }));

    const rawSourceText = this.buildRawSourceText(normalizedQuestions);

    this.saving.set(true);
    this.api
      .updateExam(current.id, {
        title,
        folderId: current.folderId,
        materialType: current.materialType,
        rawSourceText,
        defaultPaperSize: this.editPaperSize(),
        headerTemplateId: current.headerTemplateId,
        printLayoutPresetId: current.printLayoutPresetId,
        questions: normalizedQuestions,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.editMode.set(false);
          this.loadExam(current.id);
          this.toast.show('Đã lưu chỉnh sửa bài kiểm tra.', 'success');
        },
        error: (err: HttpErrorResponse) => {
          this.saving.set(false);
          this.toast.show(extractApiError(err, 'Không thể lưu chỉnh sửa bài kiểm tra.'), 'danger');
        },
      });
  }

  private loadExam(id: number, autoEdit = false): void {
    this.loading.set(true);
    this.api
      .getExamDetail(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (detail) => {
          this.loading.set(false);
          this.exam.set(detail);
          if (autoEdit) {
            this.startEdit();
          }
        },
        error: (err: HttpErrorResponse) => {
          this.loading.set(false);
          this.toast.show(extractApiError(err, 'Không thể tải chi tiết bài kiểm tra.'), 'danger');
        },
      });
  }

  private buildRawSourceText(
    questions: {
      questionOrder: number;
      content: string;
      explanation: string | null;
      options: { optionLabel: string; content: string; isCorrect: boolean }[];
    }[],
  ): string {
    return questions
      .map((q) => {
        const lines = [`Câu ${q.questionOrder}: ${q.content}`];
        for (const opt of q.options) {
          lines.push(`${opt.isCorrect ? '*' : ''}${opt.optionLabel}. ${opt.content}`);
        }
        if (q.explanation) {
          lines.push(`Giải thích: ${q.explanation}`);
        }
        return lines.join('\n');
      })
      .join('\n\n');
  }
}

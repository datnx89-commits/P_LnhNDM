import { Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import {
  ApiParsedOption,
  ApiQuestionType,
  ExamQualityCheckResponse,
  QuestionItem,
} from '../../models/authoring.model';
import { LecturerAuthoringApiService } from '../../services/lecturer-authoring-api';

@Component({
  selector: 'ef-lecturer-question-studio',
  standalone: true,
  imports: [FormsModule, RouterLink, EfIcon],
  templateUrl: './question-studio.html',
  styleUrl: './question-studio.css',
})
export class LecturerQuestionStudioPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(LecturerAuthoringApiService);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly examId = signal(0);
  protected readonly loading = signal(false);
  protected readonly questions = signal<QuestionItem[]>([]);
  protected readonly selectedIds = signal<number[]>([]);
  protected readonly qualityReport = signal<ExamQualityCheckResponse | null>(null);

  protected readonly searchQ = signal('');
  protected readonly filterType = signal('');
  protected readonly filterHasAnswer = signal<'' | 'true' | 'false'>('');
  protected readonly filterHasExplanation = signal<'' | 'true' | 'false'>('');

  protected readonly showModal = signal(false);
  protected readonly editingQuestionId = signal<number | null>(null);
  protected readonly qContent = signal('');
  protected readonly qType = signal<ApiQuestionType>('SINGLE_CHOICE');
  protected readonly qExplanation = signal('');
  protected readonly qOptions = signal<ApiParsedOption[]>([]);
  protected readonly saving = signal(false);

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id') || 0);
    this.examId.set(id);
    if (id > 0) this.loadQuestions();
  }

  protected loadQuestions(): void {
    this.loading.set(true);
    this.api
      .getExamQuestions(this.examId(), {
        q: this.searchQ(),
        type: this.filterType(),
        hasAnswer: this.filterHasAnswer() === '' ? null : this.filterHasAnswer() === 'true',
        hasExplanation: this.filterHasExplanation() === '' ? null : this.filterHasExplanation() === 'true',
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (list) => {
          this.questions.set(list);
          this.loading.set(false);
        },
        error: () => {
          this.loading.set(false);
          this.toast.show('Không tải được danh sách câu hỏi.', 'danger');
        },
      });
  }

  protected openCreateModal(): void {
    this.editingQuestionId.set(null);
    this.qContent.set('');
    this.qType.set('SINGLE_CHOICE');
    this.qExplanation.set('');
    this.qOptions.set([
      { optionOrder: 1, optionLabel: 'A', content: '', isCorrect: true },
      { optionOrder: 2, optionLabel: 'B', content: '', isCorrect: false },
      { optionOrder: 3, optionLabel: 'C', content: '', isCorrect: false },
      { optionOrder: 4, optionLabel: 'D', content: '', isCorrect: false },
    ]);
    this.showModal.set(true);
  }

  protected openEditModal(item: QuestionItem): void {
    this.editingQuestionId.set(item.id);
    this.qContent.set(item.content);
    this.qType.set(item.questionType);
    this.qExplanation.set(item.explanation ?? '');
    this.qOptions.set(
      item.options.map((o) => ({
        optionOrder: o.optionOrder,
        optionLabel: o.optionLabel,
        content: o.content,
        isCorrect: o.isCorrect,
      })),
    );
    this.showModal.set(true);
  }

  protected addOptionRow(): void {
    const nextIdx = this.qOptions().length;
    this.qOptions.update((list) => [
      ...list,
      { optionOrder: nextIdx + 1, optionLabel: String.fromCharCode(65 + nextIdx), content: '', isCorrect: false },
    ]);
  }

  protected removeOptionRow(index: number): void {
    this.qOptions.update((list) => list.filter((_, i) => i !== index));
  }

  protected saveQuestion(): void {
    this.saving.set(true);
    const payload = {
      questionType: this.qType(),
      content: this.qContent(),
      explanation: this.qExplanation(),
      options: this.qType() === 'TEXT_ONLY' ? [] : this.qOptions(),
    };
    const editId = this.editingQuestionId();
    const req$ = editId !== null
      ? this.api.updateQuestion(this.examId(), editId, payload)
      : this.api.addQuestion(this.examId(), payload);

    req$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.saving.set(false);
        this.showModal.set(false);
        this.toast.show('Đã lưu câu hỏi.', 'success');
        this.loadQuestions();
      },
      error: (err) => {
        this.saving.set(false);
        this.toast.show(err?.error?.detail ?? 'Lưu câu hỏi thất bại.', 'danger');
      },
    });
  }

  protected deleteQuestion(id: number): void {
    if (!confirm('Xóa câu hỏi này khỏi đề?')) return;
    this.api
      .deleteQuestion(this.examId(), id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.toast.show('Đã xóa câu hỏi.', 'success');
          this.loadQuestions();
        },
        error: (err) => this.toast.show(err?.error?.detail ?? 'Không thể xóa câu hỏi.', 'danger'),
      });
  }

  protected duplicateQuestion(id: number): void {
    this.api
      .duplicateQuestion(this.examId(), id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.toast.show('Đã nhân bản câu hỏi.', 'success');
          this.loadQuestions();
        },
      });
  }

  protected moveQuestion(index: number, delta: -1 | 1): void {
    const list = [...this.questions()];
    const target = index + delta;
    if (target < 0 || target >= list.length) return;
    [list[index], list[target]] = [list[target], list[index]];
    this.api
      .reorderQuestions(this.examId(), list.map((q) => q.id))
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (updated) => {
          this.questions.set(updated);
          this.toast.show('Đã đổi thứ tự câu hỏi.', 'success');
        },
      });
  }

  protected toggleQuickAnswer(q: QuestionItem, optionId: number): void {
    const currentIds = q.options.filter((o) => o.isCorrect).map((o) => o.id);
    const nextIds = currentIds.includes(optionId)
      ? currentIds.filter((id) => id !== optionId)
      : [...currentIds, optionId];
    this.api
      .updateQuestionAnswerKey(this.examId(), q.id, nextIds, q.explanation)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (updated) => {
          this.questions.update((list) => list.map((item) => (item.id === updated.id ? updated : item)));
          this.toast.show('Đã cập nhật đáp án nhanh.', 'success');
        },
      });
  }

  protected changeQuestionType(q: QuestionItem, newType: ApiQuestionType): void {
    this.api
      .updateQuestionType(this.examId(), q.id, newType)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (updated) => {
          this.questions.update((list) => list.map((item) => (item.id === updated.id ? updated : item)));
          this.toast.show('Đã đổi loại câu hỏi.', 'success');
        },
        error: (err) => this.toast.show(err?.error?.detail ?? 'Không thể đổi loại câu hỏi.', 'danger'),
      });
  }

  protected relabelAll(): void {
    this.api
      .relabelAllOptions(this.examId())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (updated) => {
          this.questions.set(updated);
          this.toast.show('Đã chuẩn hóa nhãn A–D toàn đề.', 'success');
        },
      });
  }

  protected toggleSelect(id: number): void {
    this.selectedIds.update((list) => (list.includes(id) ? list.filter((x) => x !== id) : [...list, id]));
  }

  protected bulkDeleteSelected(): void {
    const ids = this.selectedIds();
    if (ids.length === 0) return;
    if (!confirm(`Xóa ${ids.length} câu hỏi đã chọn?`)) return;
    this.api
      .bulkDeleteQuestions(this.examId(), ids)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.selectedIds.set([]);
          this.toast.show(`Đã xóa ${res.deletedCount} câu hỏi.`, 'success');
          this.loadQuestions();
        },
        error: (err) => this.toast.show(err?.error?.detail ?? 'Xóa hàng loạt thất bại.', 'danger'),
      });
  }

  protected runQualityCheck(): void {
    this.api
      .runQualityCheck(this.examId())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (report) => {
          this.qualityReport.set(report);
          this.toast.show(
            report.isReadyToPublish ? 'Đề đạt chuẩn xuất bản!' : `Phát hiện ${report.issues.length} lỗi cần xử lý.`,
            report.isReadyToPublish ? 'success' : 'warning',
          );
        },
      });
  }
}

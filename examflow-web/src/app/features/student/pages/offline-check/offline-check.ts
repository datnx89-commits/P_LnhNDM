import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import {
  AnswerKey, AnswerInput, ExamDetail, ExamSummary, Question, StudentApi, Submission,
} from '../../services/student-api';

@Component({
  selector: 'ef-student-offline-check', standalone: true,
  imports: [FormsModule, RouterLink, EfIcon],
  templateUrl: './offline-check.html', styleUrl: './offline-check.css',
})
export class StudentOfflineCheckPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(StudentApi);
  private readonly toast = inject(ToastService);
  protected readonly exams = signal<ExamSummary[]>([]);
  protected readonly selectedExam = signal<ExamDetail | null>(null);
  protected readonly selectedExamId = signal<number | null>(null);
  protected readonly activeTab = signal<'check' | 'key'>('check');
  protected readonly selectedAnswers = signal<Record<number, number[]>>({});
  protected readonly result = signal<Submission | null>(null);
  protected readonly answerKey = signal<AnswerKey | null>(null);
  protected readonly error = signal('');
  protected readonly busy = signal(false);
  protected readonly pending = signal(false);
  private requestKey: string | null = null;
  protected readonly answeredCount = computed(() =>
    Object.values(this.selectedAnswers()).filter(ids => ids.length > 0).length);

  async ngOnInit(): Promise<void> {
    try {
      const page = await firstValueFrom(this.api.exams({ hasAnswerKey: true, pageSize: 100 }));
      this.exams.set(page.items.filter(exam => exam.answerVisibility === 'WITH_ANSWERS'));
      const queryId = Number(this.route.snapshot.queryParamMap.get('examId'));
      const id = queryId > 0 ? queryId : this.exams()[0]?.id;
      if (id) await this.onExamChange(id);
    } catch { this.error.set('Không tải được danh sách đề có đáp án.'); }
  }
  protected async onExamChange(id: number): Promise<void> {
    if (!Number.isInteger(id) || id <= 0) return;
    this.selectedExamId.set(id);
    this.selectedExam.set(null);
    this.selectedAnswers.set({});
    this.result.set(null);
    this.answerKey.set(null);
    this.requestKey = null;
    this.pending.set(false);
    try {
      this.error.set('');
      const detail = await firstValueFrom(this.api.exam(id));
      if (detail.exam.answerVisibility !== 'WITH_ANSWERS' || !detail.exam.hasAnswerKey) {
        this.error.set('Đề này chưa cho phép đối chiếu đáp án.');
        return;
      }
      this.selectedExam.set(detail);
    } catch { this.error.set('Không tải được đề để đối chiếu.'); }
  }
  protected isSelected(questionId: number, optionId: number): boolean {
    return (this.selectedAnswers()[questionId] ?? []).includes(optionId);
  }
  protected pickAnswer(question: Question, optionId: number): void {
    if (this.result() || this.pending()) return;
    const previous = this.selectedAnswers()[question.id] ?? [];
    const selected = question.questionType === 'MULTIPLE_CHOICE'
      ? previous.includes(optionId)
        ? previous.filter(id => id !== optionId) : [...previous, optionId]
      : [optionId];
    this.selectedAnswers.update(answers => ({ ...answers, [question.id]: selected }));
  }
  protected async gradeNow(): Promise<void> {
    const detail = this.selectedExam();
    if (!detail || this.busy()) return;
    this.busy.set(true);
    this.requestKey ??= crypto.randomUUID();
    this.pending.set(true);
    const answers: AnswerInput[] = detail.questions.map(question => ({
      questionId: question.id,
      selectedOptionIds: this.selectedAnswers()[question.id] ?? [],
    }));
    try {
      const result = await firstValueFrom(this.api.offlineCheck(
        detail.exam.id, answers, this.requestKey));
      this.result.set(result);
      this.toast.show('Đã đối chiếu đáp án.', 'success');
    } catch { this.toast.show('Đối chiếu thất bại. Vui lòng thử lại.', 'warning'); }
    finally { this.busy.set(false); }
  }
  protected resetAnswers(): void {
    this.selectedAnswers.set({});
    this.result.set(null);
    this.requestKey = null;
    this.pending.set(false);
  }
  protected async showAnswerKey(): Promise<void> {
    this.activeTab.set('key');
    const id = this.selectedExamId();
    if (!id || this.answerKey()) return;
    try { this.answerKey.set(await firstValueFrom(this.api.answerKey(id))); }
    catch { this.toast.show('Chưa thể xem đáp án của đề này.', 'warning'); }
  }
  protected correctOptions(question: Question): string {
    const key = this.answerKey()?.answers.find(answer => answer.questionId === question.id);
    return question.options.filter(option => key?.correctOptionIds.includes(option.id))
      .map(option => option.label).join(', ');
  }
  protected resultFor(questionId: number) {
    return this.result()?.questions.find(question => question.questionId === questionId);
  }
}

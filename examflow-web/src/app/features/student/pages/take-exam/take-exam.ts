import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { SessionService } from '@core/services/session';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import {
  AnswerInput, ExamSummary, Question, REPORT_CATEGORIES, StartedAttempt, StudentApi,
} from '../../services/student-api';

interface Draft {
  started: StartedAttempt;
  answers: Record<number, number[]>;
  submitKey: string | null;
}

@Component({
  selector: 'ef-student-take-exam', standalone: true,
  imports: [FormsModule, EfIcon],
  templateUrl: './take-exam.html', styleUrl: './take-exam.css',
})
export class StudentTakeExamPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(StudentApi);
  private readonly session = inject(SessionService);
  private readonly toast = inject(ToastService);
  protected readonly exam = signal<ExamSummary | null>(null);
  protected readonly started = signal<StartedAttempt | null>(null);
  protected readonly answers = signal<Record<number, number[]>>({});
  protected readonly flaggedIds = signal<number[]>([]);
  protected readonly error = signal('');
  protected readonly submitting = signal(false);
  protected readonly submissionPending = signal(false);
  protected readonly submitModalOpen = signal(false);
  protected readonly reportModalOpen = signal(false);
  protected readonly reportQuestion = signal<Question | null>(null);
  protected readonly reportCategories = REPORT_CATEGORIES;
  protected reportCategory: string = REPORT_CATEGORIES[0].value;
  protected reportDescription = '';
  private storageKey = '';
  private submitKey: string | null = null;
  protected readonly answeredCount = computed(() =>
    Object.values(this.answers()).filter(ids => ids.length > 0).length);
  protected readonly unansweredCount = computed(() =>
    (this.started()?.questions.length ?? 0) - this.answeredCount());

  async ngOnInit(): Promise<void> {
    const examId = Number(this.route.snapshot.paramMap.get('id'));
    if (!Number.isInteger(examId) || examId <= 0) {
      this.error.set('Mã đề không hợp lệ.');
      return;
    }
    this.storageKey = `examflow.student.draft.${this.session.user()?.id}.${examId}`;
    await this.load(examId);
  }

  private async load(examId: number): Promise<void> {
    try {
      const detail = await firstValueFrom(this.api.exam(examId));
      this.exam.set(detail.exam);
      const saved = this.readDraft();
      const requestedId = Number(this.route.snapshot.queryParamMap.get('attemptId'));
      const resumeId = requestedId > 0 ? requestedId : saved?.started.attemptId;
      if (resumeId) {
        const draft = await firstValueFrom(this.api.draft(resumeId));
        if (draft.examId !== examId) throw new Error('Wrong exam');
        this.started.set(draft);
        this.answers.set(saved?.started.attemptId === resumeId
          ? saved.answers
          : Object.fromEntries(draft.answers.map(a => [a.questionId, a.selectedOptionIds])));
        this.submitKey = saved?.started.attemptId === resumeId ? saved.submitKey : null;
        this.submissionPending.set(!!this.submitKey);
        this.persist();
        return;
      }
      const shuffleQuestions = this.route.snapshot.queryParamMap.get('shuffle') === '1';
      const started = await firstValueFrom(this.api.startAttempt(examId, shuffleQuestions));
      this.started.set(started);
      this.persist();
    } catch { this.error.set('Không bắt đầu được lượt làm. Vui lòng quay lại đề.'); }
  }

  private readDraft(): Draft | null {
    try {
      const raw = sessionStorage.getItem(this.storageKey);
      if (!raw) return null;
      const draft = JSON.parse(raw) as Draft;
      return draft.started?.attemptId && Array.isArray(draft.started.questions) ? draft : null;
    } catch { return null; }
  }
  private persist(): void {
    const started = this.started();
    if (!started) return;
    try {
      sessionStorage.setItem(this.storageKey, JSON.stringify({
        started, answers: this.answers(), submitKey: this.submitKey,
      } satisfies Draft));
    } catch { this.toast.show('Trình duyệt không lưu được bài nháp.', 'warning'); }
  }
  protected selectedAnswer(questionId: number, optionId: number): boolean {
    return (this.answers()[questionId] ?? []).includes(optionId);
  }
  protected hasAnswer(questionId: number): boolean {
    return (this.answers()[questionId] ?? []).length > 0;
  }
  protected selectAnswer(question: Question, optionId: number): void {
    if (this.submissionPending()) return;
    const previous = this.answers()[question.id] ?? [];
    const selected = question.questionType === 'MULTIPLE_CHOICE'
      ? previous.includes(optionId)
        ? previous.filter(id => id !== optionId) : [...previous, optionId]
      : [optionId];
    this.answers.update(answers => ({ ...answers, [question.id]: selected }));
    this.persist();
  }
  protected isFlagged(questionId: number): boolean { return this.flaggedIds().includes(questionId); }
  protected toggleFlag(questionId: number): void {
    this.flaggedIds.update(ids => ids.includes(questionId)
      ? ids.filter(id => id !== questionId) : [...ids, questionId]);
  }
  protected jumpToQuestion(order: number): void {
    document.getElementById(`take-q-${order}`)?.scrollIntoView({ behavior: 'smooth' });
  }
  protected async saveDraft(): Promise<void> {
    const started = this.started();
    if (!started || this.submissionPending()) return;
    const answers = started.questions.map(question => ({
      questionId: question.id,
      selectedOptionIds: this.answers()[question.id] ?? [],
    }));
    try {
      await firstValueFrom(this.api.saveDraft(started.attemptId, answers));
      this.persist();
      this.toast.show('Đã lưu nháp vào hệ thống.', 'success');
    } catch { this.toast.show('Không lưu được bài nháp.', 'warning'); }
  }
  protected async confirmSubmit(): Promise<void> {
    const started = this.started();
    if (!started || this.submitting()) return;
    this.submitting.set(true);
    this.submitKey ??= crypto.randomUUID();
    this.submissionPending.set(true);
    this.persist();
    const answers: AnswerInput[] = started.questions.map(question => ({
      questionId: question.id,
      selectedOptionIds: this.answers()[question.id] ?? [],
    }));
    try {
      const result = await firstValueFrom(this.api.submitAttempt(
        started.attemptId, answers, this.submitKey));
      sessionStorage.removeItem(this.storageKey);
      this.submitModalOpen.set(false);
      await this.router.navigate(['/student/attempts', result.attemptId]);
    } catch { this.toast.show('Chưa xác nhận được kết quả nộp. Hãy thử lại cùng bài.', 'warning'); }
    finally { this.submitting.set(false); }
  }
  protected openFlagReport(question: Question): void {
    this.reportQuestion.set(question);
    this.reportModalOpen.set(true);
  }
  protected async submitQuestionReport(): Promise<void> {
    const question = this.reportQuestion();
    const examId = this.exam()?.id;
    const description = this.reportDescription.trim();
    if (!question || !examId || !description) {
      this.toast.show('Vui lòng nhập mô tả lỗi.', 'warning');
      return;
    }
    try {
      await firstValueFrom(this.api.report({
        reportScope: 'EXAM_CONTENT', examId, questionId: question.id,
        category: this.reportCategory, description,
      }));
      this.reportDescription = '';
      this.reportModalOpen.set(false);
      this.toast.show('Đã gửi báo lỗi câu hỏi.', 'success');
    } catch { this.toast.show('Không gửi được báo lỗi câu hỏi.', 'warning'); }
  }
}

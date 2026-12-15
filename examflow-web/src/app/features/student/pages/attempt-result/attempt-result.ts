import { DatePipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import {
  AnswerKey, AttemptDetail, ExamDetail, REPORT_CATEGORIES, StudentApi,
} from '../../services/student-api';

@Component({
  selector: 'ef-student-attempt-result', standalone: true,
  imports: [DatePipe, FormsModule, RouterLink, EfIcon],
  templateUrl: './attempt-result.html', styleUrl: './attempt-result.css',
})
export class StudentAttemptResultPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(StudentApi);
  private readonly toast = inject(ToastService);
  protected readonly detail = signal<AttemptDetail | null>(null);
  protected readonly exam = signal<ExamDetail | null>(null);
  protected readonly answerKey = signal<AnswerKey | null>(null);
  protected readonly error = signal('');
  protected readonly filterMode = signal<'all' | 'correct' | 'wrong'>('all');
  protected readonly reportModalOpen = signal(false);
  protected readonly reportQuestionId = signal<number | null>(null);
  protected readonly reportTarget = signal('Toàn đề');
  protected readonly practicing = signal(false);
  protected readonly practiceAnswers = signal<Record<number, number[]>>({});
  protected readonly practiceChecked = signal(false);
  protected readonly downloading = signal(false);
  protected readonly wrongQuestions = computed(() => {
    const wrongIds = new Set(this.detail()?.answers.filter(a => a.isCorrect === false).map(a => a.questionId) ?? []);
    return this.answerKey() ? this.exam()?.questions.filter(q => wrongIds.has(q.id)) ?? [] : [];
  });
  protected readonly practiceScore = computed(() => {
    const keys = new Map(this.answerKey()?.answers.map(a => [a.questionId, a.correctOptionIds]) ?? []);
    return this.wrongQuestions().filter(q => {
      const chosen = this.practiceAnswers()[q.id] ?? [];
      const correct = keys.get(q.id) ?? [];
      return chosen.length === correct.length && chosen.every(id => correct.includes(id));
    }).length;
  });
  protected readonly reportCategories = REPORT_CATEGORIES;
  protected reportCategory: string = REPORT_CATEGORIES[0].value;
  protected reportDescription = '';

  protected readonly answers = computed(() => {
    const detail = this.detail();
    if (!detail) return [];
    const questions = new Map(this.exam()?.questions.map(q => [q.id, q]) ?? []);
    const keys = new Map(this.answerKey()?.answers.map(a => [a.questionId, a]) ?? []);
    return detail.questionOrder.map((id, index) => {
      const question = questions.get(id);
      const answer = detail.answers.find(a => a.questionId === id);
      const key = keys.get(id);
      return {
        id, order: index + 1, content: question?.content ?? 'Nội dung đề không còn khả dụng.',
        selected: question?.options.filter(o => answer?.selectedOptionIds.includes(o.id)) ?? [],
        correct: question?.options.filter(o => key?.correctOptionIds.includes(o.id)) ?? [],
        isCorrect: answer?.isCorrect ?? null,
        explanation: key?.explanation ?? null,
      };
    });
  });
  protected readonly filteredAnswers = computed(() => {
    const mode = this.filterMode();
    return this.answers().filter(answer => mode === 'all'
      || (mode === 'correct' && answer.isCorrect === true)
      || (mode === 'wrong' && answer.isCorrect === false));
  });
  protected readonly correctAnswersCount = computed(() =>
    this.answers().filter(answer => answer.isCorrect === true).length);
  protected readonly wrongAnswersCount = computed(() =>
    this.answers().filter(answer => answer.isCorrect === false).length);

  ngOnInit(): void { void this.load(); }
  protected async load(): Promise<void> {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (!Number.isInteger(id) || id <= 0) {
      this.error.set('Mã lượt làm không hợp lệ.');
      return;
    }
    try {
      this.error.set('');
      const detail = await firstValueFrom(this.api.attempt(id));
      this.detail.set(detail);
      const exam = await firstValueFrom(this.api.exam(detail.attempt.examId));
      this.exam.set(exam);
      if (exam.exam.answerVisibility === 'WITH_ANSWERS' && exam.exam.hasAnswerKey) {
        this.answerKey.set(await firstValueFrom(this.api.answerKey(exam.exam.id)));
      }
    } catch {
      if (!this.detail()) this.error.set('Không tìm thấy lượt làm hoặc bạn không có quyền xem.');
    }
  }
  protected async downloadResultPdf(): Promise<void> {
    const id = this.detail()?.attempt.attemptId;
    if (!id || this.downloading()) return;
    this.downloading.set(true);
    try {
      const blob = await firstValueFrom(this.api.resultPdf(id));
      const url = URL.createObjectURL(blob);
      const link = document.createElement('a'); link.href = url; link.download = `result-${id}.pdf`; link.click();
      URL.revokeObjectURL(url);
    } catch { this.toast.show('Không xuất được PDF kết quả.', 'warning'); }
    finally { this.downloading.set(false); }
  }
  protected togglePractice(): void {
    this.practicing.update(value => !value);
    this.practiceAnswers.set({});
    this.practiceChecked.set(false);
  }
  protected choosePractice(questionId: number, optionId: number, multiple: boolean): void {
    if (this.practiceChecked()) return;
    const previous = this.practiceAnswers()[questionId] ?? [];
    const selected = multiple
      ? previous.includes(optionId) ? previous.filter(id => id !== optionId) : [...previous, optionId]
      : [optionId];
    this.practiceAnswers.update(answers => ({ ...answers, [questionId]: selected }));
  }
  protected openReportModal(questionId: number | null, order?: number): void {
    this.reportQuestionId.set(questionId);
    this.reportTarget.set(order ? `Câu ${order}` : 'Toàn đề');
    this.reportModalOpen.set(true);
  }
  protected async submitReport(): Promise<void> {
    const examId = this.detail()?.attempt.examId;
    const description = this.reportDescription.trim();
    if (!examId || !description) {
      this.toast.show('Vui lòng nhập nội dung báo lỗi.', 'warning');
      return;
    }
    const questionId = this.reportQuestionId();
    try {
      await firstValueFrom(this.api.report({
        reportScope: questionId ? 'EXAM_CONTENT' : 'VIOLATION_OR_SYSTEM',
        examId, ...(questionId ? { questionId } : {}),
        category: this.reportCategory, description,
      }));
      this.reportDescription = '';
      this.reportModalOpen.set(false);
      this.toast.show('Đã gửi báo cáo lỗi.', 'success');
    } catch { this.toast.show('Không gửi được báo cáo lỗi.', 'warning'); }
  }
}

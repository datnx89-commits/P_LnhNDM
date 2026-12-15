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

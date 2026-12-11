import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { map } from 'rxjs';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import {
  ExamOption,
  REPORT_CATEGORIES,
  StudentErrorReport,
  findStudentExam,
  studentReportsStore,
} from '../../models/student.mock';

@Component({
  selector: 'ef-student-take-exam',
  standalone: true,
  imports: [FormsModule, EfIcon],
  templateUrl: './take-exam.html',
  styleUrl: './take-exam.css',
})
export class StudentTakeExamPage {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  private readonly examId = toSignal(
    this.route.paramMap.pipe(map((p) => Number(p.get('id')) || 1)),
    { initialValue: 1 },
  );

  protected readonly exam = computed(() => findStudentExam(this.examId()));
  protected readonly answers = signal<Record<number, ExamOption['label']>>({});
  protected readonly flaggedIds = signal<number[]>([]);

  protected readonly answeredCount = computed(() => Object.keys(this.answers()).length);
  protected readonly unansweredCount = computed(
    () => this.exam().questions.length - this.answeredCount(),
  );

  protected readonly submitModalOpen = signal(false);
  protected readonly reportModalOpen = signal(false);
  protected readonly reportQuestionNumber = signal(1);
  protected readonly reportCategories = REPORT_CATEGORIES;
  protected reportCategory: StudentErrorReport['category'] = 'Sai đáp án';
  protected reportDescription = '';

  protected selectedAnswer(questionId: number): ExamOption['label'] | undefined {
    return this.answers()[questionId];
  }

  protected selectAnswer(questionId: number, label: ExamOption['label']): void {
    this.answers.update((prev) => ({ ...prev, [questionId]: label }));
  }

  protected isFlagged(questionId: number): boolean {
    return this.flaggedIds().includes(questionId);
  }

  protected toggleFlag(questionId: number): void {
    this.flaggedIds.update((list) =>
      list.includes(questionId) ? list.filter((id) => id !== questionId) : [...list, questionId],
    );
  }

  protected jumpToQuestion(questionNumber: number): void {
    const el = document.getElementById(`take-q-${questionNumber}`);
    el?.scrollIntoView({ behavior: 'smooth', block: 'center' });
  }

  protected saveDraft(): void {
    this.toast.show('Đã lưu nháp bài làm (IN_PROGRESS).', 'info');
  }

  protected confirmSubmit(): void {
    this.submitModalOpen.set(false);
    this.toast.show('Đã nộp bài và tự động chấm điểm thành công!', 'success');
    this.router.navigate(['/student/attempts', 1]);
  }

  protected openFlagReport(questionNumber: number): void {
    this.reportQuestionNumber.set(questionNumber);
    this.reportModalOpen.set(true);
  }

  protected submitQuestionReport(): void {
    const desc = this.reportDescription.trim();
    if (!desc) {
      this.toast.show('Vui lòng nhập mô tả lỗi của câu hỏi.', 'warning');
      return;
    }
    studentReportsStore.update((list) => [
      {
        id: Date.now(),
        examId: this.exam().id,
        examTitle: this.exam().title,
        questionLabel: `Câu ${this.reportQuestionNumber()}`,
        category: this.reportCategory,
        description: desc,
        status: 'PENDING',
        response: null,
        createdAt: 'Vừa xong',
      },
      ...list,
    ]);
    this.reportDescription = '';
    this.reportModalOpen.set(false);
    this.toast.show('Đã gửi báo cáo lỗi câu hỏi.', 'success');
  }
}

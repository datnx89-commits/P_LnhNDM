import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { map } from 'rxjs';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import {
  REPORT_CATEGORIES,
  StudentErrorReport,
  findStudentAttempt,
  studentReportsStore,
} from '../../models/student.mock';

@Component({
  selector: 'ef-student-attempt-result',
  standalone: true,
  imports: [FormsModule, RouterLink, EfIcon],
  templateUrl: './attempt-result.html',
  styleUrl: './attempt-result.css',
})
export class StudentAttemptResultPage {
  private readonly route = inject(ActivatedRoute);
  private readonly toast = inject(ToastService);

  private readonly attemptId = toSignal(
    this.route.paramMap.pipe(map((p) => Number(p.get('id')) || 1)),
    { initialValue: 1 },
  );

  protected readonly attempt = computed(() => findStudentAttempt(this.attemptId()));
  protected readonly filterMode = signal<'all' | 'correct' | 'wrong'>('all');

  protected readonly correctAnswersCount = computed(
    () => this.attempt().answers.filter((a) => a.isCorrect).length,
  );
  protected readonly wrongAnswersCount = computed(
    () => this.attempt().answers.filter((a) => !a.isCorrect).length,
  );

  protected readonly filteredAnswers = computed(() => {
    const mode = this.filterMode();
    const list = this.attempt().answers;
    if (mode === 'correct') return list.filter((a) => a.isCorrect);
    if (mode === 'wrong') return list.filter((a) => !a.isCorrect);
    return list;
  });

  protected readonly reportModalOpen = signal(false);
  protected readonly reportTarget = signal('Toàn đề');
  protected readonly reportCategories = REPORT_CATEGORIES;
  protected reportCategory: StudentErrorReport['category'] = 'Sai đáp án';
  protected reportDescription = '';

  protected openReportModal(target: string): void {
    this.reportTarget.set(target);
    this.reportModalOpen.set(true);
  }

  protected submitReport(): void {
    const desc = this.reportDescription.trim();
    if (!desc) {
      this.toast.show('Vui lòng nhập nội dung báo lỗi.', 'warning');
      return;
    }
    studentReportsStore.update((list) => [
      {
        id: Date.now(),
        examId: this.attempt().examId,
        examTitle: this.attempt().examTitle,
        questionLabel: this.reportTarget(),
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
    this.toast.show('Đã gửi báo cáo lỗi thành công!', 'success');
  }
}

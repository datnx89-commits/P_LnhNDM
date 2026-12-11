import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { map } from 'rxjs';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { ExamOption, STUDENT_EXAMS, findStudentExam } from '../../models/student.mock';

@Component({
  selector: 'ef-student-offline-check',
  standalone: true,
  imports: [FormsModule, RouterLink, EfIcon],
  templateUrl: './offline-check.html',
  styleUrl: './offline-check.css',
})
export class StudentOfflineCheckPage {
  private readonly route = inject(ActivatedRoute);
  private readonly toast = inject(ToastService);

  protected readonly exams = STUDENT_EXAMS;
  protected readonly optionLabels: ExamOption['label'][] = ['A', 'B', 'C', 'D'];

  private readonly initialExamId = toSignal(
    this.route.queryParamMap.pipe(map((p) => Number(p.get('examId')) || 1)),
    { initialValue: 1 },
  );

  protected readonly selectedExamId = signal(this.initialExamId());
  protected readonly selectedExam = computed(() => findStudentExam(this.selectedExamId()));
  protected readonly activeTab = signal<'check' | 'key'>('check');
  protected readonly selectedAnswers = signal<Record<number, ExamOption['label']>>({});
  protected readonly checked = signal(false);

  protected readonly answeredCount = computed(() => Object.keys(this.selectedAnswers()).length);

  protected readonly correctCount = computed(() => {
    const picked = this.selectedAnswers();
    return this.selectedExam().questions.filter((q) => picked[q.id] === q.correctAnswer).length;
  });

  protected readonly scorePercent = computed(() => {
    const total = this.selectedExam().questions.length;
    if (total === 0) return '0.0';
    return ((this.correctCount() / total) * 100).toFixed(1);
  });

  protected onExamChange(id: number): void {
    this.selectedExamId.set(id);
    this.selectedAnswers.set({});
    this.checked.set(false);
  }

  protected pickAnswer(questionId: number, label: ExamOption['label']): void {
    this.selectedAnswers.update((prev) => ({ ...prev, [questionId]: label }));
  }

  protected gradeNow(): void {
    this.checked.set(true);
    this.toast.show(
      `Kết quả đối chiếu: ${this.correctCount()}/${this.selectedExam().questions.length} câu đúng (${this.scorePercent()}%).`,
      'success',
    );
  }

  protected resetAnswers(): void {
    this.selectedAnswers.set({});
    this.checked.set(false);
  }
}

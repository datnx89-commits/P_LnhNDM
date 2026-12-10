import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { map } from 'rxjs';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import {
  REPORT_CATEGORIES,
  STUDENT_ATTEMPTS,
  StudentErrorReport,
  findStudentExam,
  studentBookmarkedIds,
  studentReportsStore,
  toggleStudentBookmark,
} from '../../models/student.mock';
import { StudentLibraryApiService } from '../../services/student-library';

export interface ExamDetailPreviewQuestion {
  id: number;
  number: number;
  content: string;
  options: { label: string; content: string }[];
}

export interface ExamDetailVm {
  id: number;
  title: string;
  subjectName: string;
  paperSize: string;
  durationMinutes: number;
  questions: ExamDetailPreviewQuestion[];
}

const CATEGORY_TO_API: Record<StudentErrorReport['category'], string> = {
  'Sai đáp án': 'WRONG_ANSWER',
  'Lỗi hiển thị': 'DISPLAY_ERROR',
  'Thiếu dữ kiện': 'MISSING_DATA',
  'Vi phạm quy định': 'POLICY_VIOLATION',
};

@Component({
  selector: 'ef-student-exam-detail',
  standalone: true,
  imports: [FormsModule, RouterLink, EfIcon],
  templateUrl: './exam-detail.html',
  styleUrl: './exam-detail.css',
})
export class StudentExamDetailPage {
  private readonly route = inject(ActivatedRoute);
  private readonly toast = inject(ToastService);
  private readonly api = inject(StudentLibraryApiService);

  private readonly examId = toSignal(
    this.route.paramMap.pipe(map((p) => Number(p.get('id')) || 1)),
    { initialValue: 1 },
  );

  private readonly apiExam = signal<ExamDetailVm | null>(null);
  private readonly apiBookmarked = signal<boolean | null>(null);

  protected readonly exam = computed<ExamDetailVm>(() => {
    const live = this.apiExam();
    return live !== null ? live : findStudentExam(this.examId());
  });

  protected readonly isBookmarked = computed(() => {
    const live = this.apiBookmarked();
    return live !== null ? live : studentBookmarkedIds().includes(this.exam().id);
  });

  protected readonly examAttempts = computed(() =>
    STUDENT_ATTEMPTS.filter((a) => a.examId === this.exam().id),
  );

  protected selectedPaperSize = 'A4';
  protected shufflePdf = false;
  protected shuffleOnline = false;

  protected readonly reportModalOpen = signal(false);
  protected readonly reportCategories = REPORT_CATEGORIES;
  protected reportCategory: StudentErrorReport['category'] = 'Sai đáp án';
  protected reportDescription = '';

  constructor() {
    effect(() => {
      const id = this.examId();
      this.api.getExamDetail(id).subscribe({
        next: (res) => {
          this.apiExam.set({
            id: res.id,
            title: res.title,
            subjectName: res.subjectName,
            paperSize: res.defaultPaperSize,
            durationMinutes: Math.max(15, res.questionCount * 2),
            questions: res.questions.map((q) => ({
              id: q.id,
              number: q.number,
              content: q.content,
              options: q.options.map((o) => ({ label: o.label, content: o.content })),
            })),
          });
          this.apiBookmarked.set(res.isBookmarked);
        },
        error: () => {
          this.apiExam.set(null);
          this.apiBookmarked.set(null);
        },
      });
    });
  }

  protected onToggleBookmark(): void {
    const current = this.isBookmarked();
    const id = this.exam().id;

    if (this.apiExam() !== null) {
      const req$ = current ? this.api.removeBookmark(id) : this.api.addBookmark(id);
      req$.subscribe({
        next: () => {
          this.apiBookmarked.set(!current);
          this.toast.show(
            current ? 'Đã bỏ đề khỏi danh sách yêu thích.' : 'Đã lưu đề vào danh sách yêu thích.',
            current ? 'info' : 'success',
          );
        },
        error: () => this.toast.show('Không thể cập nhật trạng thái lưu đề.', 'warning'),
      });
      return;
    }

    const added = toggleStudentBookmark(id);
    this.toast.show(
      added ? 'Đã lưu đề vào danh sách yêu thích.' : 'Đã bỏ đề khỏi danh sách yêu thích.',
      added ? 'success' : 'info',
    );
  }

  protected downloadCleanPdf(): void {
    const mode = this.shufflePdf ? 'đã trộn câu hỏi' : 'thứ tự gốc';
    this.toast.show(
      `Đang tải PDF sạch khổ ${this.selectedPaperSize} (${mode}, ẩn đáp án - BR-13).`,
      'success',
    );
  }

  protected submitReport(): void {
    const desc = this.reportDescription.trim();
    if (!desc) {
      this.toast.show('Vui lòng nhập mô tả chi tiết lỗi cần báo cáo.', 'warning');
      return;
    }

    if (this.apiExam() !== null) {
      this.api
        .submitErrorReport({
          examId: this.exam().id,
          questionId: null,
          reportScope: this.reportCategory === 'Vi phạm quy định' ? 'VIOLATION_OR_SYSTEM' : 'EXAM_CONTENT',
          category: CATEGORY_TO_API[this.reportCategory] ?? 'OTHER',
          description: desc,
        })
        .subscribe({
          next: () => {
            this.reportDescription = '';
            this.reportModalOpen.set(false);
            this.toast.show('Đã gửi báo cáo lỗi thành công!', 'success');
          },
          error: (err: HttpErrorResponse) => {
            const detail = err.error?.detail ?? 'Không thể gửi báo cáo lỗi.';
            this.toast.show(detail, 'warning');
          },
        });
      return;
    }

    studentReportsStore.update((list) => [
      {
        id: Date.now(),
        examId: this.exam().id,
        examTitle: this.exam().title,
        questionLabel: 'Toàn đề',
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

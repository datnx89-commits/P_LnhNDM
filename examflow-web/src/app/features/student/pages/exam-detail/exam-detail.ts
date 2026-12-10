import { Component, computed, inject, signal } from '@angular/core';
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

  private readonly examId = toSignal(
    this.route.paramMap.pipe(map((p) => Number(p.get('id')) || 1)),
    { initialValue: 1 },
  );

  protected readonly exam = computed(() => findStudentExam(this.examId()));
  protected readonly isBookmarked = computed(() => studentBookmarkedIds().includes(this.exam().id));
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

  protected onToggleBookmark(): void {
    const added = toggleStudentBookmark(this.exam().id);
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

import { DatePipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import {
  AttemptSummary, ExamDetail, REPORT_CATEGORIES, StudentApi,
} from '../../services/student-api';

@Component({
  selector: 'ef-student-exam-detail', standalone: true,
  imports: [DatePipe, FormsModule, RouterLink, EfIcon],
  templateUrl: './exam-detail.html', styleUrl: './exam-detail.css',
})
export class StudentExamDetailPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(StudentApi);
  private readonly toast = inject(ToastService);
  protected readonly detail = signal<ExamDetail | null>(null);
  protected readonly examAttempts = signal<AttemptSummary[]>([]);
  protected readonly error = signal('');
  protected readonly reportModalOpen = signal(false);
  protected readonly reportCategories = REPORT_CATEGORIES;
  protected selectedPaperSize = 'A4';
  protected shufflePdf = false;
  protected shuffleOnline = false;
  protected reportCategory: string = REPORT_CATEGORIES[0].value;
  protected reportQuestionId = 0;
  protected reportDescription = '';

  protected isContentReport(): boolean {
    return (
      this.reportCategory === 'WRONG_ANSWER'
      || this.reportCategory === 'DISPLAY_ERROR'
      || this.reportCategory === 'MISSING_DATA'
    );
  }

  ngOnInit(): void { void this.load(); }
  protected async load(): Promise<void> {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (!Number.isInteger(id) || id <= 0) {
      this.error.set('Mã đề không hợp lệ.');
      return;
    }
    this.error.set('');
    try {
      const [detail, attempts] = await Promise.all([
        firstValueFrom(this.api.exam(id)),
        firstValueFrom(this.api.attempts({ pageSize: 100 })),
      ]);
      this.detail.set(detail);
      this.selectedPaperSize = detail.exam.defaultPaperSize;
      this.reportQuestionId = detail.questions[0]?.id ?? 0;
      this.examAttempts.set(attempts.items.filter(item => item.examId === id));
    } catch { this.error.set('Không tìm thấy đề hoặc không thể tải dữ liệu.'); }
  }
  protected async onToggleBookmark(): Promise<void> {
    const exam = this.detail()?.exam;
    if (!exam) return;
    try {
      await firstValueFrom(exam.isBookmarked
        ? this.api.removeBookmark(exam.id) : this.api.addBookmark(exam.id));
      this.detail.update(data => data ? {
        ...data, exam: { ...data.exam, isBookmarked: !data.exam.isBookmarked },
      } : data);
      this.toast.show(exam.isBookmarked ? 'Đã bỏ lưu đề.' : 'Đã lưu đề.', 'success');
    } catch { this.toast.show('Không cập nhật được đề đã lưu.', 'warning'); }
  }
  protected async downloadCleanPdf(): Promise<void> {
    const id = this.detail()?.exam.id;
    if (!id) return;
    try {
      const blob = await firstValueFrom(this.api.pdf(id, this.selectedPaperSize, this.shufflePdf));
      const url = URL.createObjectURL(blob);
      const link = document.createElement('a');
      link.href = url;
      link.download = `exam-${id}.pdf`;
      link.click();
      URL.revokeObjectURL(url);
    } catch { this.toast.show('Không tải được PDF.', 'warning'); }
  }
  protected async submitReport(): Promise<void> {
    const description = this.reportDescription.trim();
    const id = this.detail()?.exam.id;
    if (!id || !description) {
      this.toast.show('Vui lòng nhập mô tả lỗi.', 'warning');
      return;
    }
    try {
      const sendToLecturer = this.isContentReport() && this.reportQuestionId > 0;
      await firstValueFrom(this.api.report(
        sendToLecturer
          ? {
              reportScope: 'EXAM_CONTENT',
              examId: id,
              questionId: this.reportQuestionId,
              category: this.reportCategory,
              description,
            }
          : {
              reportScope: 'VIOLATION_OR_SYSTEM',
              examId: id,
              category: this.reportCategory,
              description,
            },
      ));
      this.reportDescription = '';
      this.reportModalOpen.set(false);
      this.toast.show(
        sendToLecturer ? 'Đã gửi báo cáo lỗi nội dung tới Giảng viên.' : 'Đã gửi báo cáo vi phạm/hệ thống tới Admin.',
        'success',
      );
    } catch { this.toast.show('Không gửi được báo cáo lỗi.', 'warning'); }
  }
}

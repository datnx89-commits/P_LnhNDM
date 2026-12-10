import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ToastService } from '@core/services/toast';
import { EfIcon } from '@shared/components/ef-icon/ef-icon';
import { AdminPublicExam, INITIAL_ADMIN_PUBLIC_EXAMS } from '../../models/admin.mock';

@Component({
  selector: 'ef-admin-public-exams',
  standalone: true,
  imports: [FormsModule, EfIcon],
  host: {
    '(document:keydown.escape)': 'closeModal()',
  },
  templateUrl: './public-exams.html',
  styleUrl: './public-exams.css',
})
export class AdminPublicExamsPage {
  private readonly toast = inject(ToastService);

  protected readonly exams = signal<AdminPublicExam[]>(INITIAL_ADMIN_PUBLIC_EXAMS);
  protected readonly query = signal('');
  protected readonly statusFilter = signal<'' | 'VISIBLE' | 'HIDDEN'>('');

  protected readonly moderatingExam = signal<AdminPublicExam | null>(null);
  protected readonly formError = signal('');
  protected moderationReason = '';

  protected readonly filteredExams = computed(() => {
    const q = this.query().trim().toLowerCase();
    const status = this.statusFilter();
    return this.exams().filter((e) => {
      const matchQuery =
        !q ||
        e.title.toLowerCase().includes(q) ||
        e.subjectName.toLowerCase().includes(q) ||
        e.lecturerName.toLowerCase().includes(q);
      const matchStatus =
        !status || (status === 'HIDDEN' ? e.isModeratedHidden : !e.isModeratedHidden);
      return matchQuery && matchStatus;
    });
  });

  protected openModerateModal(exam: AdminPublicExam): void {
    this.formError.set('');
    this.moderationReason = '';
    this.moderatingExam.set(exam);
  }

  protected closeModal(): void {
    this.moderatingExam.set(null);
    this.formError.set('');
  }

  protected confirmHideExam(): void {
    const exam = this.moderatingExam();
    const reason = this.moderationReason.trim();
    if (!exam) return;
    if (!reason) {
      this.formError.set('Vui lòng nhập lý do kiểm duyệt để gửi giảng viên và ghi Audit Log.');
      return;
    }
    this.exams.update((list) =>
      list.map((item) =>
        item.id === exam.id ? { ...item, isModeratedHidden: true, moderationReason: reason } : item,
      ),
    );
    this.closeModal();
    this.toast.show('Đã ẩn đề công khai, gửi thông báo & ghi Audit Log.', 'info');
  }

  protected restoreExam(exam: AdminPublicExam): void {
    this.exams.update((list) =>
      list.map((item) =>
        item.id === exam.id
          ? { ...item, isModeratedHidden: false, moderationReason: undefined }
          : item,
      ),
    );
    this.toast.show(`Đã khôi phục hiển thị đề "${exam.title}" & ghi Audit Log.`, 'success');
  }
}
